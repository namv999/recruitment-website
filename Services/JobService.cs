using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.IO;
using System.Web;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Company;
using recruitment_website.Models.Job;
using recruitment_website.Models.Shared;

namespace recruitment_website.Services
{
    public class JobService : IJobService
    {
        private const int MaxKeywordLength = 100;
        private const int MaxSkillsPerCard = 5;
        // Bound in-memory ranking work while ensuring the candidate sees the newest relevant opportunities.
        private const int MatchSortCap = 200;

        // Sửa tin đang công khai thì đưa về "chờ duyệt" để Admin duyệt lại (tránh qua mặt khâu duyệt bằng cách sửa sau khi được duyệt).
        // Muốn cho sửa tin đang công khai mà không cần duyệt lại: đổi thành false.
        private const bool RequireReapprovalOnEdit = true;

        private readonly recruitment_dbEntities _db;
        private readonly IMatchingService _matchingService;

        public JobService(recruitment_dbEntities db)
        {
            _db = db;
            _matchingService = new MatchingService(db);
        }

        public void Search(JobSearchViewModel model, long? currentUserId, string currentUserRole)
        {
            NormalizeFilter(model);
            model.CanUseMatchSort = currentUserId.HasValue && currentUserRole == UserRole.Candidate;
            if (!model.CanUseMatchSort && model.Sort == JobSort.Match)
                model.Sort = JobSort.Newest;
            if (!model.CanUseMatchSort || model.Sort != JobSort.Match)
                model.MinMatch = null;

            // 1. Query gốc: chỉ tin đang công khai và chưa hết hạn
            var now = DateTime.Now;
            IQueryable<jobs> query = PublicJobsQuery(now);

            // 2. Nối điều kiện lọc — chỉ nối khi có giá trị
            if (!string.IsNullOrEmpty(model.Keyword))
            {
                string keyword = model.Keyword;
                query = query.Where(j => j.title.Contains(keyword)); // EF6 dịch thành LIKE '%...%'
            }

            if (model.CategoryId.HasValue)
            {
                int categoryId = model.CategoryId.Value;
                query = query.Where(j => j.category_id == categoryId && j.job_categories.is_active);
            }

            if (!string.IsNullOrEmpty(model.City))
            {
                string city = model.City;
                query = query.Where(j => j.city == city);
            }

            if (!string.IsNullOrEmpty(model.Level))
            {
                string level = model.Level;
                query = query.Where(j => j.level == level);
            }

            if (!string.IsNullOrEmpty(model.EmploymentType))
            {
                string employmentType = model.EmploymentType;
                query = query.Where(j => j.employment_type == employmentType);
            }

            if (!string.IsNullOrEmpty(model.WorkMode))
            {
                string workMode = model.WorkMode;
                query = query.Where(j => j.work_mode == workMode);
            }

            // Lương: khoảng lương của tin giao với khoảng người dùng chọn.
            // Tin chỉ có 1 đầu (min hoặc max) thì dùng đầu đó; tin không ghi lương (thỏa thuận) bị loại khi đang lọc lương.
            if (model.SalaryMin.HasValue)
            {
                int salaryMin = model.SalaryMin.Value;
                query = query.Where(j => (j.salary_max ?? j.salary_min) >= salaryMin);
            }

            if (model.SalaryMax.HasValue)
            {
                int salaryMax = model.SalaryMax.Value;
                query = query.Where(j => (j.salary_min ?? j.salary_max) <= salaryMax);
            }

            // 3. Get the candidate profile once; the same ID is used for ranking and saved-job state.
            long? candidateId = null;
            if (model.CanUseMatchSort)
            {
                candidateId = _db.candidates.AsNoTracking()
                    .Where(candidate => candidate.user_id == currentUserId.Value)
                    .Select(candidate => (long?)candidate.id)
                    .FirstOrDefault();
            }

            int filteredItemCount = query.Count();
            List<JobCardViewModel> rows;
            IDictionary<long, decimal?> matchScores = null;

            if (model.Sort == JobSort.Match && model.CanUseMatchSort)
            {
                var newestJobs = query.OrderByDescending(j => j.published_at).ThenByDescending(j => j.id)
                    .Take(MatchSortCap)
                    .Select(j => new { j.id, j.published_at })
                    .ToList();
                var newestIds = newestJobs.Select(j => j.id).ToList();
                bool candidateHasSkills;
                matchScores = _matchingService.CalculateScores(candidateId ?? 0L, newestIds, out candidateHasSkills);
                model.HasCandidateSkills = candidateHasSkills;
                model.MatchSortCapped = filteredItemCount > MatchSortCap;

                var rankedJobs = newestJobs
                    .Select(job => new
                    {
                        job.id,
                        job.published_at,
                        Score = matchScores[job.id]
                    })
                    .Where(job => !model.MinMatch.HasValue
                        || (job.Score.HasValue && job.Score.Value >= model.MinMatch.Value))
                    .OrderBy(job => job.Score.HasValue ? 0 : 1)
                    .ThenByDescending(job => job.Score)
                    .ThenByDescending(job => job.published_at)
                    .ThenByDescending(job => job.id)
                    .ToList();

                model.TotalItems = rankedJobs.Count;
                ClampPage(model);
                var pageIds = rankedJobs.Skip((model.Page - 1) * model.PageSize)
                    .Take(model.PageSize)
                    .Select(job => job.id)
                    .ToList();

                // One projection query fetches only the current page's cards; order is restored below.
                var pageRows = query.Where(job => pageIds.Contains(job.id))
                    .Select(j => new JobCardViewModel
                    {
                        Id = j.id,
                        Title = j.title,
                        CompanyName = j.companies.name,
                        CompanyLogoUrl = j.companies.logo_url,
                        CoverImageUrl = j.cover_image_url,
                        City = j.city,
                        EmploymentType = j.employment_type,
                        Level = j.level,
                        WorkMode = j.work_mode,
                        SalaryMin = j.salary_min,
                        SalaryMax = j.salary_max,
                        Currency = j.currency,
                        PublishedAt = j.published_at
                    }).ToList().ToDictionary(job => job.Id);
                rows = pageIds.Where(pageRows.ContainsKey).Select(id => pageRows[id]).ToList();
            }
            else
            {
                model.TotalItems = filteredItemCount;
                ClampPage(model);

                IOrderedQueryable<jobs> orderedQuery;
                switch (model.Sort)
                {
                    case JobSort.SalaryDesc:
                        orderedQuery = query.OrderBy(j => j.salary_min.HasValue ? 0 : 1)
                            .ThenByDescending(j => j.salary_min)
                            .ThenByDescending(j => j.published_at)
                            .ThenByDescending(j => j.id);
                        break;
                    case JobSort.ExpiresSoon:
                        orderedQuery = query.OrderBy(j => j.expires_at.HasValue ? 0 : 1)
                            .ThenBy(j => j.expires_at)
                            .ThenByDescending(j => j.published_at)
                            .ThenByDescending(j => j.id);
                        break;
                    default:
                        orderedQuery = query.OrderByDescending(j => j.published_at)
                            .ThenByDescending(j => j.id);
                        break;
                }

                rows = orderedQuery.Skip((model.Page - 1) * model.PageSize).Take(model.PageSize)
                    .Select(j => new JobCardViewModel
                    {
                        Id = j.id,
                        Title = j.title,
                        CompanyName = j.companies.name,
                        CompanyLogoUrl = j.companies.logo_url,
                        CoverImageUrl = j.cover_image_url,
                        City = j.city,
                        EmploymentType = j.employment_type,
                        Level = j.level,
                        WorkMode = j.work_mode,
                        SalaryMin = j.salary_min,
                        SalaryMax = j.salary_max,
                        Currency = j.currency,
                        PublishedAt = j.published_at
                    }).ToList();

                if (model.CanUseMatchSort)
                {
                    bool candidateHasSkills;
                    matchScores = _matchingService.CalculateScores(candidateId ?? 0L, rows.Select(job => job.Id).ToList(), out candidateHasSkills);
                    model.HasCandidateSkills = candidateHasSkills;
                }
            }

            // 4. Kỹ năng của các tin trong trang (1 query riêng, tránh N+1)
            var jobIds = rows.Select(r => r.Id).ToList();
            bool canSave = false;
            var savedJobIds = new HashSet<long>();
            if (candidateId.HasValue && jobIds.Count > 0)
            {
                canSave = true;
                savedJobIds = new HashSet<long>(_db.saved_jobs.AsNoTracking()
                    .Where(saved => saved.candidate_id == candidateId.Value && jobIds.Contains(saved.job_id))
                    .Select(saved => saved.job_id)
                    .ToList());
            }

            var skillRows = jobIds.Count == 0
                ? new List<JobSkillName>()
                : _db.job_skills
                    .AsNoTracking()
                    .Where(js => jobIds.Contains(js.job_id))
                    .OrderByDescending(js => js.weight)
                    .Select(js => new JobSkillName { JobId = js.job_id, Name = js.skills.name })
                    .ToList();

            model.Jobs = rows.Select(r =>
            {
                r.CanSave = canSave;
                r.IsSaved = savedJobIds.Contains(r.Id);
                r.ShowMatchBadge = model.CanUseMatchSort;
                r.MatchScore = matchScores != null && matchScores.ContainsKey(r.Id) ? matchScores[r.Id] : null;
                r.SkillNames = skillRows
                    .Where(s => s.JobId == r.Id)
                    .Select(s => s.Name)
                    .Take(MaxSkillsPerCard)
                    .ToList();
                return r;
            }).ToList();

            // 5. Dữ liệu cho dropdown bộ lọc
            LoadFilterOptions(model);
        }

        public JobDetailViewModel GetDetail(long id, long? currentUserId, string currentUserRole)
        {
            var job = _db.jobs
                .AsNoTracking()
                .Include(j => j.companies)
                .Include(j => j.job_categories)
                .FirstOrDefault(j => j.id == id);

            if (job == null) return null;

            bool isOwner = currentUserId.HasValue
                && currentUserRole == UserRole.Employer
                && _db.company_members.Any(m => m.company_id == job.company_id && m.user_id == currentUserId.Value);
            bool isAdmin = currentUserRole == UserRole.Admin;

            bool isPublic = IsPublicJob(job, DateTime.Now);

            // Tin chưa công khai (draft/pending/paused/closed/expired): chỉ chủ tin hoặc Admin xem được
            if (!isPublic && !isOwner && !isAdmin) return null;

            // Chỉ đếm lượt xem của người xem bình thường trên tin đang công khai.
            // Cập nhật bằng SQL trực tiếp để cộng dồn an toàn khi nhiều người xem cùng lúc và không đổi updated_at.
            int viewCount = job.view_count;
            if (isPublic && !isOwner && !isAdmin)
            {
                _db.Database.ExecuteSqlCommand("UPDATE jobs SET view_count = view_count + 1 WHERE id = @p0", id);
                viewCount++;
            }

            var skills = _db.job_skills
                .AsNoTracking()
                .Where(js => js.job_id == id)
                .Select(js => new
                {
                    Name = js.skills.name,
                    js.importance,
                    js.weight,
                    js.min_proficiency,
                    js.min_years
                })
                .ToList()
                .OrderBy(s => Array.IndexOf(SkillImportance.All, s.importance))
                .ThenByDescending(s => s.weight)
                .Select(s => new JobSkillItemViewModel
                {
                    Name = s.Name,
                    Importance = s.importance,
                    MinProficiency = s.min_proficiency,
                    MinYears = s.min_years
                })
                .ToList();

            var gallery = _db.job_images.AsNoTracking()
                .Where(image => image.job_id == id)
                .OrderBy(image => image.sort_order)
                .ThenBy(image => image.id)
                .Select(image => new JobImageViewModel { Url = image.image_url, Caption = image.caption })
                .ToList();

            var company = job.companies;
            var companyContact = _db.company_members.AsNoTracking()
                .Where(m => m.company_id == job.company_id
                    && (m.member_role == CompanyMemberRole.Owner || m.member_role == CompanyMemberRole.Recruiter))
                .OrderBy(m => m.user_id == job.posted_by ? 0 : 1)
                .ThenBy(m => m.member_role == CompanyMemberRole.Owner ? 0 : 1)
                .ThenBy(m => m.user_id)
                .Select(m => new CompanyContactViewModel
                {
                    FullName = m.full_name,
                    Position = m.position,
                    Phone = m.phone
                })
                .FirstOrDefault();

            // ---- Trạng thái của ứng viên đang xem (module C) ----
            bool isCandidate = currentUserRole == UserRole.Candidate && currentUserId.HasValue;
            bool hasApplied = false, isSaved = false, profileIncomplete = false, hasNoCv = false;
            long? applicationId = null;

            if (isCandidate)
            {
                long uid = currentUserId.Value;
                var cand = _db.candidates.AsNoTracking().FirstOrDefault(cd => cd.user_id == uid);
                if (cand != null)
                {
                    long cid = cand.id;
                    applicationId = _db.applications
                        .Where(a => a.job_id == id && a.candidate_id == cid)
                        .Select(a => (long?)a.id)
                        .FirstOrDefault();
                    hasApplied = applicationId.HasValue;
                    isSaved = _db.saved_jobs.Any(s => s.job_id == id && s.candidate_id == cid);
                    profileIncomplete = string.IsNullOrWhiteSpace(cand.phone) || string.IsNullOrWhiteSpace(cand.city);
                    hasNoCv = !_db.cvs.Any(cv => cv.candidate_id == cid);
                }
                else
                {
                    profileIncomplete = true;
                    hasNoCv = true;
                }
            }

            return new JobDetailViewModel
            {
                Id = job.id,
                Title = job.title,
                CategoryName = job.job_categories != null ? job.job_categories.name : null,
                Description = job.description,
                Requirements = job.requirements,
                Benefits = job.benefits,
                CoverImageUrl = job.cover_image_url,
                EmploymentType = job.employment_type,
                Level = job.level,
                WorkMode = job.work_mode,
                City = job.city,
                Address = job.address,
                SalaryMin = job.salary_min,
                SalaryMax = job.salary_max,
                SalaryNegotiable = job.salary_negotiable,
                Currency = job.currency,
                MinExperienceYears = job.min_experience_years,
                MinEducation = job.min_education,
                Headcount = job.headcount,
                Status = job.status,
                PublishedAt = job.published_at,
                ExpiresAt = job.expires_at,
                ViewCount = viewCount,
                Skills = skills,
                Gallery = gallery,
                SimilarJobs = GetSimilarJobs(id, job.category_id, job.city, 4),
                CompanyId = company.id,
                CompanyName = company.name,
                CompanyLogoUrl = company.logo_url,
                CompanyIndustry = company.industry,
                CompanySize = company.company_size,
                CompanyCity = company.city,
                CompanyWebsite = company.website,
                CompanyAddress = company.address,
                CompanyDescription = company.description,
                CompanyIsVerified = company.is_verified,
                CompanyContact = companyContact,
                IsOwner = isOwner,
                IsLoggedIn = currentUserId.HasValue,
                IsCandidate = isCandidate,
                HasApplied = hasApplied,
                ApplicationId = applicationId,
                IsSaved = isSaved,
                ProfileIncomplete = profileIncomplete,
                HasNoCv = hasNoCv
            };
        }

        public List<JobCardViewModel> GetSimilarJobs(long jobId, int? categoryId, string city, int limit = 4)
        {
            var now = DateTime.Now;
            var query = _db.jobs.AsNoTracking()
                .Where(j => j.id != jobId
                    && j.status == JobStatus.Published
                    && (!j.expires_at.HasValue || j.expires_at.Value >= now));

            if (categoryId.HasValue)
            {
                query = query.OrderByDescending(j => j.category_id == categoryId.Value)
                    .ThenByDescending(j => j.city == city)
                    .ThenByDescending(j => j.published_at)
                    .ThenByDescending(j => j.id);
            }
            else if (!string.IsNullOrEmpty(city))
            {
                query = query.OrderByDescending(j => j.city == city)
                    .ThenByDescending(j => j.published_at)
                    .ThenByDescending(j => j.id);
            }
            else
            {
                query = query.OrderByDescending(j => j.published_at)
                    .ThenByDescending(j => j.id);
            }

            return query.Take(limit)
                .Select(j => new JobCardViewModel
                {
                    Id = j.id,
                    Title = j.title,
                    CompanyName = j.companies.name,
                    CompanyLogoUrl = j.companies.logo_url,
                    CoverImageUrl = j.cover_image_url,
                    City = j.city,
                    EmploymentType = j.employment_type,
                    Level = j.level,
                    WorkMode = j.work_mode,
                    SalaryMin = j.salary_min,
                    SalaryMax = j.salary_max,
                    Currency = j.currency,
                    PublishedAt = j.published_at
                })
                .ToList();
        }

        public long? GetCompanyId(long userId)
        {
            return _db.company_members
                .Where(m => m.user_id == userId && m.member_role != CompanyMemberRole.Viewer)
                .Select(m => (long?)m.company_id)
                .FirstOrDefault();
        }

        public string ValidateGalleryChange(JobFormViewModel model, long? jobId)
        {
            var uploads = GetGalleryUploads(model);
            var removeIds = (model.RemoveGalleryImageIds ?? new List<long>()).Where(id => id > 0).Distinct().ToList();
            int existingCount = 0;
            if (jobId.HasValue)
            {
                var currentImages = _db.job_images.AsNoTracking()
                    .Where(image => image.job_id == jobId.Value)
                    .Select(image => image.id)
                    .ToList();
                existingCount = currentImages.Count - currentImages.Count(id => removeIds.Contains(id));
            }

            if (existingCount + uploads.Count > 8)
                return "Mỗi tin tuyển dụng tối đa 8 ảnh trong thư viện.";

            for (int i = 0; i < uploads.Count; i++)
            {
                string error = CompanyLogoStorage.ValidateJobGalleryImage(uploads[i]);
                if (error != null) return error;
            }

            foreach (var image in model.ExistingGalleryImages ?? new List<JobGalleryFormImageViewModel>())
            {
                if (image == null) continue;
                if (image.Caption != null && image.Caption.Length > 200)
                    return "Chú thích ảnh tối đa 200 ký tự.";
                if (image.SortOrder < 0 || image.SortOrder > short.MaxValue)
                    return "Thứ tự ảnh không hợp lệ.";
            }

            return null;
        }

        /// <summary>
        /// Shared public-job filter for MVC pages and the session-independent Web API.
        /// </summary>
        public IQueryable<jobs> PublicJobsQuery(DateTime now)
        {
            return _db.jobs.AsNoTracking().Where(job => job.status == JobStatus.Published
                && (job.expires_at == null || job.expires_at >= now)
                && !job.closed_by_admin
                && (job.reject_reason == null || job.reject_reason == string.Empty));
        }

        public static bool IsPublicJob(jobs job, DateTime now)
        {
            return job != null && job.status == JobStatus.Published
                && (!job.expires_at.HasValue || job.expires_at.Value >= now)
                && !job.closed_by_admin
                && (job.reject_reason == null || job.reject_reason == string.Empty);
        }

        public bool CategoryExists(int categoryId, long? existingJobId = null)
        {
            return _db.job_categories.Any(c => c.id == categoryId
                && (c.is_active || (existingJobId.HasValue
                    && _db.jobs.Any(job => job.id == existingJobId.Value && job.category_id == categoryId))));
        }

        public bool ValidateSkillCriteria(JobFormViewModel model, long? existingJobId, out string error)
        {
            error = null;
            if (model == null)
            {
                error = "Danh sách tiêu chí kỹ năng không hợp lệ.";
                return false;
            }

            var selectedIds = model.SelectedSkillIds ?? new List<int>();
            var submittedCriteria = model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>();
            // Keep posting resilient when the browser does not run job.js: every selected skill gets defaults.
            var criteria = submittedCriteria.Where(item => item != null).ToList();
            var criteriaIds = new HashSet<int>(criteria.Select(item => item.SkillId));
            foreach (var skillId in selectedIds.Distinct())
            {
                if (!criteriaIds.Contains(skillId))
                {
                    criteria.Add(new JobSkillCriteriaViewModel
                    {
                        SkillId = skillId,
                        Importance = SkillImportance.Required,
                        Weight = 5,
                        MinProficiency = 1,
                        MinYears = 0
                    });
                }
            }
            model.SkillCriteria = criteria;
            if (criteria.Any(item => item == null))
            {
                error = "Danh sách tiêu chí kỹ năng không hợp lệ.";
                return false;
            }

            var ids = criteria.Select(item => item.SkillId).ToList();
            if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Count)
            {
                error = "Kỹ năng không hợp lệ hoặc bị chọn trùng.";
                return false;
            }

            if (criteria.Any(item => !SkillImportance.All.Contains(item.Importance)
                || item.Weight < 1 || item.Weight > 10
                || item.MinProficiency < 1 || item.MinProficiency > 5
                || item.MinYears < 0 || item.MinYears * 2m != decimal.Truncate(item.MinYears * 2m)))
            {
                error = "Một hoặc nhiều tiêu chí kỹ năng nằm ngoài giá trị cho phép.";
                return false;
            }

            if (selectedIds.Distinct().Count() != selectedIds.Count
                || !selectedIds.OrderBy(id => id).SequenceEqual(ids.OrderBy(id => id)))
            {
                error = "Danh sách kỹ năng đã chọn không khớp với bảng tiêu chí.";
                return false;
            }

            var existingJobSkillIds = existingJobId.HasValue
                ? _db.job_skills.AsNoTracking().Where(skill => skill.job_id == existingJobId.Value)
                    .Select(skill => skill.skill_id).ToList()
                : new List<int>();
            if (ids.Count > 0 && _db.skills.AsNoTracking().Count(skill => ids.Contains(skill.id)
                && ((skill.is_active && (skill.category_id == null || skill.skill_categories.is_active))
                    || existingJobSkillIds.Contains(skill.id))) != ids.Count)
            {
                error = "Một hoặc nhiều kỹ năng đã ngừng sử dụng hoặc không còn tồn tại.";
                return false;
            }

            return true;
        }

        public void LoadFormOptions(JobFormViewModel model, long? existingJobId = null)
        {
            int? currentCategoryId = existingJobId.HasValue
                ? _db.jobs.Where(job => job.id == existingJobId.Value).Select(job => job.category_id).FirstOrDefault()
                : null;
            model.CategoryOptions = _db.job_categories.AsNoTracking()
                .Where(category => category.is_active || (currentCategoryId.HasValue && category.id == currentCategoryId.Value))
                .OrderBy(category => category.name)
                .ToList()
                .Select(category => new SelectListItem
                {
                    Value = category.id.ToString(),
                    Text = category.is_active ? category.name : category.name + " (Ngừng sử dụng)",
                    Selected = model.CategoryId == category.id
                })
                .ToList();

            var currentlyAssignedSkillIds = existingJobId.HasValue
                ? _db.job_skills.AsNoTracking().Where(skill => skill.job_id == existingJobId.Value)
                    .Select(skill => skill.skill_id).ToList()
                : new List<int>();
            var postedSkillIds = model.SelectedSkillIds ?? new List<int>();
            var skillOptions = _db.skills
                .AsNoTracking()
                .Where(skill => (skill.is_active && (skill.category_id == null || skill.skill_categories.is_active))
                    || (currentlyAssignedSkillIds.Contains(skill.id) && postedSkillIds.Contains(skill.id)))
                .OrderBy(s => s.name)
                .Select(s => new SkillOptionViewModel
                {
                    Id = s.id,
                    Name = s.name,
                    CategoryName = s.skill_categories == null
                        ? "Chưa phân nhóm"
                        : (s.skill_categories.is_active ? s.skill_categories.name : s.skill_categories.name + " (đã ngừng)"),
                    IsSelectable = s.is_active && (s.category_id == null || s.skill_categories.is_active)
                })
                .ToList();

            model.SkillSelector = new SkillSelectorViewModel
            {
                FieldName = "SelectedSkillIds",
                Options = skillOptions,
                SelectedIds = model.SelectedSkillIds != null && model.SelectedSkillIds.Count > 0
                    ? model.SelectedSkillIds
                    : (model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>()).Where(item => item != null).Select(item => item.SkillId).ToList()
            };

            var skillNames = skillOptions.ToDictionary(option => option.Id, option => option.Name);
            foreach (var criteria in model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>())
            {
                string name;
                if (criteria != null && skillNames.TryGetValue(criteria.SkillId, out name))
                    criteria.SkillName = name;
            }
        }

        public IList<JobSuggestionViewModel> Suggest(string keyword)
        {
            string escaped = keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
            string pattern = "%" + escaped + "%";
            DateTime now = DateTime.Now;
            const string sql = @"SELECT TOP (5)
                    j.id AS Id, j.title AS Title, c.name AS Company, j.city AS City,
                    j.salary_min AS SalaryMin, j.salary_max AS SalaryMax, j.currency AS Currency
                FROM dbo.jobs AS j
                INNER JOIN dbo.companies AS c ON c.id = j.company_id
                WHERE j.status = @p0
                  AND (j.expires_at IS NULL OR j.expires_at >= @p1)
                  AND j.closed_by_admin = 0
                  AND (j.reject_reason IS NULL OR j.reject_reason = N'')
                  AND j.title LIKE @p2 ESCAPE N'\'
                ORDER BY j.published_at DESC, j.id DESC";

            return _db.Database.SqlQuery<RawJobSuggestion>(sql, JobStatus.Published, now, pattern)
                .ToList()
                .Select(row => new JobSuggestionViewModel
                {
                    Id = row.Id,
                    Title = row.Title,
                    Company = row.Company,
                    City = row.City,
                    Salary = JobDisplayHelper.Salary(row.SalaryMin, row.SalaryMax, row.Currency)
                }).ToList();
        }

        public JobPreviewViewModel GetPublicPreview(long id)
        {
            var row = PublicJobsQuery(DateTime.Now).Where(job => job.id == id)
                .Select(job => new
                {
                    job.id, job.title, Company = job.companies.name, job.city,
                    job.salary_min, job.salary_max, job.currency, job.level,
                    job.employment_type, job.work_mode, job.expires_at,
                    job.description, job.cover_image_url
                }).FirstOrDefault();
            if (row == null) return null;

            var skills = _db.job_skills.AsNoTracking().Where(skill => skill.job_id == id)
                .OrderByDescending(skill => skill.weight).ThenBy(skill => skill.skills.name)
                .Select(skill => skill.skills.name).Take(6).ToList();
            string summary = row.description ?? "";
            if (summary.Length > 220) summary = summary.Substring(0, 220);

            return new JobPreviewViewModel
            {
                Id = row.id, Title = row.title, Company = row.Company, City = row.city,
                Salary = JobDisplayHelper.Salary(row.salary_min, row.salary_max, row.currency),
                Level = row.level, EmploymentType = row.employment_type, WorkMode = row.work_mode,
                ExpiresAt = row.expires_at, Summary = summary, Skills = skills,
                CoverUrl = row.cover_image_url
            };
        }

        public long Create(JobCreateViewModel model, long userId, HttpServerUtilityBase server)
        {
            string galleryError = ValidateGalleryChange(model, null);
            if (galleryError != null) throw new InvalidDataException(galleryError);

            long? companyId = GetCompanyId(userId);
            if (!companyId.HasValue)
                throw new InvalidOperationException("Tài khoản chưa thuộc công ty nào.");

            var now = DateTime.Now;

            var job = new jobs
            {
                company_id = companyId.Value,
                posted_by = userId,
                slug = GenerateUniqueSlug(model.Title),
                currency = "VND",
                status = JobStatus.Pending,   // luôn chờ Admin duyệt, không cho người đăng tự chọn trạng thái
                published_at = null,
                view_count = 0,
                created_at = now,
                updated_at = now
            };
            ApplyFormFields(job, model);

            string newCoverUrl = null;
            if (model.CoverImage != null && model.CoverImage.ContentLength > 0)
            {
                string validationError = CompanyLogoStorage.ValidateJobCover(model.CoverImage);
                if (validationError != null) throw new InvalidDataException(validationError);
                newCoverUrl = CompanyLogoStorage.SaveJobCover(model.CoverImage, server);
                job.cover_image_url = newCoverUrl;
            }

            var newGalleryUrls = new List<string>();
            try
            {
                foreach (var file in GetGalleryUploads(model))
                {
                    string validationError = CompanyLogoStorage.ValidateJobGalleryImage(file);
                    if (validationError != null) throw new InvalidDataException(validationError);
                    string imageUrl = CompanyLogoStorage.SaveJobGalleryImage(file, server);
                    newGalleryUrls.Add(imageUrl);
                    job.job_images.Add(new job_images
                    {
                        image_url = imageUrl,
                        sort_order = (short)(job.job_images.Count + 1),
                        created_at = now
                    });
                }
            }
            catch
            {
                DeleteNewCoverQuietly(newCoverUrl, server);
                DeleteNewGalleryQuietly(newGalleryUrls, server);
                throw;
            }

            foreach (var criteria in model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>())
            {
                job.job_skills.Add(new job_skills
                {
                    skill_id = criteria.SkillId,
                    importance = criteria.Importance,
                    weight = (byte)criteria.Weight,
                    min_proficiency = (byte)criteria.MinProficiency,
                    min_years = criteria.MinYears
                });
            }

            _db.jobs.Add(job);
            try
            {
                _db.SaveChanges(); // 1 lần SaveChanges = 1 transaction cho cả tin, job_skills và cover URL
            }
            catch
            {
                DeleteNewCoverQuietly(newCoverUrl, server);
                DeleteNewGalleryQuietly(newGalleryUrls, server);
                throw;
            }

            return job.id;
        }

        public JobEditViewModel GetForEdit(long id, long userId)
        {
            var job = ManageableJobs(userId)
                .Include(j => j.job_skills.Select(js => js.skills))
                .Include(j => j.job_images)
                .AsNoTracking()
                .FirstOrDefault(j => j.id == id);

            if (job == null) return null;

            var model = new JobEditViewModel
            {
                Id = job.id,
                CurrentStatus = job.status,
                WillBeReviewedAgain = NeedsReapproval(job.status),
                RejectReason = job.reject_reason,
                ClosedByAdmin = job.closed_by_admin,
                CategoryId = job.category_id,
                Title = job.title,
                Description = job.description,
                Requirements = job.requirements,
                Benefits = job.benefits,
                CoverImageUrl = job.cover_image_url,
                 ExistingGalleryImages = job.job_images.OrderBy(image => image.sort_order).ThenBy(image => image.id).Select(image => new JobGalleryFormImageViewModel
                 {
                     Id = image.id,
                     Url = image.image_url,
                     Caption = image.caption,
                     SortOrder = image.sort_order
                 }).ToList(),
                EmploymentType = job.employment_type,
                Level = job.level,
                WorkMode = job.work_mode,
                City = job.city,
                Address = job.address,
                SalaryMin = job.salary_min,
                SalaryMax = job.salary_max,
                SalaryNegotiable = job.salary_negotiable,
                MinExperienceYears = job.min_experience_years,
                MinEducation = job.min_education,
                Headcount = job.headcount,
                ExpiresAt = job.expires_at.HasValue ? (DateTime?)job.expires_at.Value.Date : null,
                SelectedSkillIds = job.job_skills.Select(js => js.skill_id).ToList(),
                SkillCriteria = job.job_skills.Select(js => new JobSkillCriteriaViewModel
                {
                    SkillId = js.skill_id,
                    SkillName = js.skills.name,
                    Importance = js.importance,
                    Weight = js.weight,
                    MinProficiency = js.min_proficiency,
                    MinYears = js.min_years
                }).ToList()
            };

            LoadFormOptions(model, job.id);
            return model;
        }

        public string Update(JobEditViewModel model, long userId, HttpServerUtilityBase server)
        {
            var job = ManageableJobs(userId)
                .Include(j => j.job_skills)
                .Include(j => j.job_images)
                .FirstOrDefault(j => j.id == model.Id);

            if (job == null || job.closed_by_admin) return null;
            if (!JobStatus.IsEditable(job.status)) return null;

            string galleryError = ValidateGalleryChange(model, job.id);
            if (galleryError != null) throw new InvalidDataException(galleryError);

            bool hasNewCover = model.CoverImage != null && model.CoverImage.ContentLength > 0;
            var galleryUploads = GetGalleryUploads(model);
            var removeIds = (model.RemoveGalleryImageIds ?? new List<long>()).Where(id => id > 0).Distinct().ToList();
            var imagesToRemove = job.job_images.Where(image => removeIds.Contains(image.id)).ToList();
            var newGalleryUrls = new List<string>();
            bool removeCover = model.RemoveCoverImage && !string.IsNullOrEmpty(job.cover_image_url) && !hasNewCover;
            bool hasGalleryChanges = galleryUploads.Count > 0 || imagesToRemove.Count > 0 || HasGalleryMetadataChanges(job, model);
            bool mediaOnlyChange = (hasNewCover || removeCover || hasGalleryChanges) && !HasNonMediaChanges(job, model);
            string oldCoverUrl = job.cover_image_url;
            string newCoverUrl = null;
            if (hasNewCover)
            {
                string validationError = CompanyLogoStorage.ValidateJobCover(model.CoverImage);
                if (validationError != null) throw new InvalidDataException(validationError);
                newCoverUrl = CompanyLogoStorage.SaveJobCover(model.CoverImage, server);
                job.cover_image_url = newCoverUrl;
            }
            else if (removeCover)
            {
                job.cover_image_url = null;
            }

            foreach (var image in model.ExistingGalleryImages ?? new List<JobGalleryFormImageViewModel>())
            {
                if (image == null) continue;
                var existingImage = job.job_images.FirstOrDefault(item => item.id == image.Id);
                if (existingImage == null || imagesToRemove.Any(item => item.id == existingImage.id)) continue;
                existingImage.caption = string.IsNullOrWhiteSpace(image.Caption) ? null : image.Caption.Trim();
                existingImage.sort_order = (short)Math.Max(0, Math.Min(short.MaxValue, image.SortOrder));
            }

            try
            {
                foreach (var file in galleryUploads)
                {
                    string validationError = CompanyLogoStorage.ValidateJobGalleryImage(file);
                    if (validationError != null) throw new InvalidDataException(validationError);
                    string imageUrl = CompanyLogoStorage.SaveJobGalleryImage(file, server);
                    newGalleryUrls.Add(imageUrl);
                    job.job_images.Add(new job_images
                    {
                        image_url = imageUrl,
                        sort_order = (short)(job.job_images.Count + 1),
                        created_at = DateTime.Now
                    });
                }
            }
            catch
            {
                DeleteNewCoverQuietly(newCoverUrl, server);
                DeleteNewGalleryQuietly(newGalleryUrls, server);
                throw;
            }
            foreach (var image in imagesToRemove) _db.job_images.Remove(image);

            bool wasRejected = job.status == JobStatus.Draft && !string.IsNullOrWhiteSpace(job.reject_reason);
            ApplyFormFields(job, model); // slug giữ nguyên để link cũ không hỏng

            if (mediaOnlyChange)
            {
                // Chỉ đổi ảnh bìa hoặc gallery thì giữ nguyên trạng thái và lý do xử lý hiện tại.
            }
            else if (wasRejected)
            {
                job.status = JobStatus.Pending;
                job.reject_reason = null;
                job.rejected_at = null;
                job.published_at = null;
            }
            else if (NeedsReapproval(job.status))
            {
                job.status = JobStatus.Pending;
                job.published_at = null;
            }

            // Đồng bộ tiêu chí trên khóa job_id + skill_id: giữ dòng cũ để cập nhật, bỏ dòng bị bỏ chọn.
            var criteriaBySkillId = (model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>())
                .ToDictionary(item => item.SkillId);
            var toRemove = job.job_skills.Where(js => !criteriaBySkillId.ContainsKey(js.skill_id)).ToList();
            foreach (var js in toRemove)
                _db.job_skills.Remove(js);

            foreach (var criteria in criteriaBySkillId.Values)
            {
                var existing = job.job_skills.FirstOrDefault(js => js.skill_id == criteria.SkillId);
                if (existing == null)
                {
                    existing = new job_skills { skill_id = criteria.SkillId };
                    job.job_skills.Add(existing);
                }

                existing.importance = criteria.Importance;
                existing.weight = (byte)criteria.Weight;
                existing.min_proficiency = (byte)criteria.MinProficiency;
                existing.min_years = criteria.MinYears;
            }

            job.updated_at = DateTime.Now;
            try
            {
                _db.SaveChanges();
            }
            catch
            {
                DeleteNewCoverQuietly(newCoverUrl, server);
                DeleteNewGalleryQuietly(newGalleryUrls, server);
                throw;
            }

            if ((hasNewCover || removeCover) && !string.IsNullOrEmpty(oldCoverUrl) && oldCoverUrl != job.cover_image_url)
                DeleteOldCoverQuietly(oldCoverUrl, server);
            foreach (var image in imagesToRemove) DeleteOldGalleryQuietly(image.image_url, server);

            return job.status;
        }

        public List<JobManageItemViewModel> GetMyJobs(long userId)
        {
            var rows = ManageableJobs(userId)
                .AsNoTracking()
                .OrderByDescending(j => j.created_at)
                .ThenByDescending(j => j.id)
                .Select(j => new
                {
                    j.id,
                    j.title,
                    j.status,
                    j.headcount,
                    j.view_count,
                    ApplicationCount = j.applications.Count(),
                    j.created_at,
                    j.published_at,
                    j.expires_at,
                    j.reject_reason,
                    j.closed_by_admin
                })
                .ToList();

            return rows.Select(r => new JobManageItemViewModel
            {
                Id = r.id,
                Title = r.title,
                Status = r.status,
                Headcount = r.headcount,
                ViewCount = r.view_count,
                ApplicationCount = r.ApplicationCount,
                CreatedAt = r.created_at,
                PublishedAt = r.published_at,
                ExpiresAt = r.expires_at,
                RejectReason = r.reject_reason,
                ClosedByAdmin = r.closed_by_admin
            }).ToList();
        }

        public StatusChangeResult Pause(long id, long userId)
        {
            return ChangeStatus(id, userId, new[] { JobStatus.Published }, JobStatus.Paused);
        }

        public StatusChangeResult Resume(long id, long userId)
        {
            return ChangeStatus(id, userId, new[] { JobStatus.Paused }, JobStatus.Published);
        }

        public StatusChangeResult Close(long id, long userId)
        {
            return ChangeStatus(id, userId,
                new[] { JobStatus.Draft, JobStatus.Pending, JobStatus.Published, JobStatus.Paused },
                JobStatus.Closed);
        }

        private StatusChangeResult ChangeStatus(long id, long userId, string[] allowedFrom, string newStatus)
        {
            var job = ManageableJobs(userId).FirstOrDefault(j => j.id == id);
            if (job == null) return StatusChangeResult.NotFound;
            if (job.closed_by_admin) return StatusChangeResult.AdminClosed;
            if (!allowedFrom.Contains(job.status)) return StatusChangeResult.InvalidState;

            job.status = newStatus;
            if (newStatus == JobStatus.Closed) job.closed_by_admin = false;
            job.updated_at = DateTime.Now;
            _db.SaveChanges();

            return StatusChangeResult.Success;
        }

        // Tin đang công khai hoặc tạm dừng mà bị sửa nội dung thì phải được duyệt lại
        private static bool NeedsReapproval(string status)
        {
            return RequireReapprovalOnEdit && (status == JobStatus.Published || status == JobStatus.Paused);
        }

        // Các tin mà user được quyền quản lý: tin của công ty mà user là thành viên (trừ vai trò chỉ xem)
        private IQueryable<jobs> ManageableJobs(long userId)
        {
            return _db.jobs.Where(j => j.companies.company_members
                .Any(m => m.user_id == userId && m.member_role != CompanyMemberRole.Viewer));
        }

        // Ghi các trường nhập từ form (dùng chung cho Create và Update)
        private static void ApplyFormFields(jobs job, JobFormViewModel model)
        {
            job.category_id = model.CategoryId;
            job.title = model.Title.Trim();
            job.description = model.Description.Trim();
            job.requirements = CleanText(model.Requirements);
            job.benefits = CleanText(model.Benefits);
            job.employment_type = model.EmploymentType;
            job.level = model.Level;
            job.work_mode = model.WorkMode;
            job.city = CleanText(model.City);
            job.address = CleanText(model.Address);
            job.salary_min = model.SalaryMin;
            job.salary_max = model.SalaryMax;
            job.salary_negotiable = model.SalaryNegotiable;
            job.min_experience_years = model.MinExperienceYears;
            job.min_education = CleanText(model.MinEducation);
            job.headcount = (short)model.Headcount;
            job.expires_at = model.ExpiresAt.HasValue ? (DateTime?)EndOfDay(model.ExpiresAt.Value) : null;
        }

        private string GenerateUniqueSlug(string title)
        {
            string baseSlug = SlugHelper.ToSlug(title, 240);
            string candidate = baseSlug;
            int suffix = 2;

            while (_db.jobs.Any(j => j.slug == candidate))
            {
                candidate = baseSlug + "-" + suffix;
                suffix++;
            }
            return candidate;
        }

        private static string CleanText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        // Hạn nộp chọn theo ngày -> hết hạn vào cuối ngày đó
        private static DateTime EndOfDay(DateTime date)
        {
            return date.Date.AddDays(1).AddSeconds(-1);
        }

        private static bool HasNonMediaChanges(jobs job, JobEditViewModel model)
        {
            if (job.category_id != model.CategoryId || job.title != (model.Title ?? "").Trim()
                || job.description != (model.Description ?? "").Trim()
                || job.requirements != CleanText(model.Requirements) || job.benefits != CleanText(model.Benefits)
                || job.employment_type != model.EmploymentType || job.level != model.Level
                || job.work_mode != model.WorkMode || job.city != CleanText(model.City)
                || job.address != CleanText(model.Address) || job.salary_min != model.SalaryMin
                || job.salary_max != model.SalaryMax || job.salary_negotiable != model.SalaryNegotiable
                || job.min_experience_years != model.MinExperienceYears || job.min_education != CleanText(model.MinEducation)
                || job.headcount != model.Headcount)
                return true;

            DateTime? postedExpiry = model.ExpiresAt.HasValue ? (DateTime?)EndOfDay(model.ExpiresAt.Value) : null;
            if (job.expires_at != postedExpiry) return true;

            var criteria = model.SkillCriteria ?? new List<JobSkillCriteriaViewModel>();
            if (job.job_skills.Count != criteria.Count) return true;
            foreach (var criterion in criteria)
            {
                var existing = job.job_skills.FirstOrDefault(skill => skill.skill_id == criterion.SkillId);
                if (existing == null || existing.importance != criterion.Importance || existing.weight != criterion.Weight
                    || existing.min_proficiency != criterion.MinProficiency || existing.min_years != criterion.MinYears)
                    return true;
            }
            return false;
        }

        private static void DeleteNewCoverQuietly(string coverUrl, HttpServerUtilityBase server)
        {
            if (string.IsNullOrEmpty(coverUrl)) return;
            try { CompanyLogoStorage.DeleteOwnedJobCover(coverUrl, server); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Unable to remove uncommitted job cover: {0}", ex); }
        }

        private static List<HttpPostedFileBase> GetGalleryUploads(JobFormViewModel model)
        {
            return (model.GalleryImages ?? Enumerable.Empty<HttpPostedFileBase>())
                .Where(file => file != null && file.ContentLength > 0)
                .ToList();
        }

        private static bool HasGalleryMetadataChanges(jobs job, JobFormViewModel model)
        {
            foreach (var posted in model.ExistingGalleryImages ?? new List<JobGalleryFormImageViewModel>())
            {
                if (posted == null) continue;
                var existing = job.job_images.FirstOrDefault(image => image.id == posted.Id);
                if (existing == null) continue;
                if (existing.caption != (string.IsNullOrWhiteSpace(posted.Caption) ? null : posted.Caption.Trim())
                    || existing.sort_order != posted.SortOrder)
                    return true;
            }
            return false;
        }

        private static void DeleteNewGalleryQuietly(IEnumerable<string> imageUrls, HttpServerUtilityBase server)
        {
            foreach (string imageUrl in imageUrls ?? Enumerable.Empty<string>())
            {
                try { CompanyLogoStorage.DeleteOwnedJobGalleryImage(imageUrl, server); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Unable to remove uncommitted job gallery image: {0}", ex); }
            }
        }

        private static void DeleteOldGalleryQuietly(string imageUrl, HttpServerUtilityBase server)
        {
            try { CompanyLogoStorage.DeleteOwnedJobGalleryImage(imageUrl, server); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Unable to remove deleted job gallery image: {0}", ex); }
        }

        private static void DeleteOldCoverQuietly(string coverUrl, HttpServerUtilityBase server)
        {
            try { CompanyLogoStorage.DeleteOwnedJobCover(coverUrl, server); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Unable to remove replaced job cover: {0}", ex); }
        }

        // Làm sạch dữ liệu từ query string: giá trị lạ bị bỏ, không ném lỗi
        private static void NormalizeFilter(JobSearchViewModel model)
        {
            model.Keyword = string.IsNullOrWhiteSpace(model.Keyword) ? null : model.Keyword.Trim();
            if (model.Keyword != null && model.Keyword.Length > MaxKeywordLength)
                model.Keyword = model.Keyword.Substring(0, MaxKeywordLength);

            model.City = string.IsNullOrWhiteSpace(model.City) ? null : model.City.Trim();

            if (!JobLevel.All.Contains(model.Level)) model.Level = null;
            if (!EmploymentType.All.Contains(model.EmploymentType)) model.EmploymentType = null;
            if (!WorkMode.All.Contains(model.WorkMode)) model.WorkMode = null;
            if (!JobSort.All.Contains(model.Sort)) model.Sort = JobSort.Newest;
            if (model.MinMatch.HasValue && !JobSearchViewModel.AllowedMinMatchValues.Contains(model.MinMatch.Value))
                model.MinMatch = null;

            if (model.SalaryMin.HasValue && model.SalaryMin.Value < 0) model.SalaryMin = null;
            if (model.SalaryMax.HasValue && model.SalaryMax.Value < 0) model.SalaryMax = null;

            // Người dùng nhập ngược khoảng lương -> đổi chỗ
            if (model.SalaryMin.HasValue && model.SalaryMax.HasValue && model.SalaryMin.Value > model.SalaryMax.Value)
            {
                int tmp = model.SalaryMin.Value;
                model.SalaryMin = model.SalaryMax;
                model.SalaryMax = tmp;
            }
        }

        private static void ClampPage(JobSearchViewModel model)
        {
            if (model.Page > model.TotalPages) model.Page = model.TotalPages;
            if (model.Page < 1) model.Page = 1;
        }

        private void LoadFilterOptions(JobSearchViewModel model)
        {
            model.CategoryOptions = _db.job_categories
                .AsNoTracking()
                .Where(category => category.is_active)
                .OrderBy(c => c.name)
                .ToList()
                .Select(c => new SelectListItem
                {
                    Value = c.id.ToString(),
                    Text = c.name,
                    Selected = model.CategoryId == c.id
                })
                .ToList();

            var now = DateTime.Now;
            model.CityOptions = _db.jobs
                .AsNoTracking()
                .Where(j => j.status == JobStatus.Published
                         && (j.expires_at == null || j.expires_at >= now)
                         && !j.closed_by_admin
                         && (j.reject_reason == null || j.reject_reason == string.Empty)
                         && j.city != null && j.city != "")
                .Select(j => j.city)
                .Distinct()
                .OrderBy(c => c)
                .ToList()
                .Select(c => new SelectListItem { Value = c, Text = c, Selected = c == model.City })
                .ToList();
        }

        public class RawJobSuggestion
        {
            public long Id { get; set; }
            public string Title { get; set; }
            public string Company { get; set; }
            public string City { get; set; }
            public int? SalaryMin { get; set; }
            public int? SalaryMax { get; set; }
            public string Currency { get; set; }
        }

        private class JobSkillName
        {
            public long JobId { get; set; }
            public string Name { get; set; }
        }
    }
}
