using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Filters;
using recruitment_website.Models.Application;
using recruitment_website.Models.Candidate;
using recruitment_website.Models.Shared;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    public class ApplicationController : BaseController
    {
        private const int ApplicationPageSize = 20;

        private readonly recruitment_dbEntities _db = new recruitment_dbEntities();
        private readonly IApplicationService _applicationService;
        private readonly IMatchingService _matchingService;
        private readonly INotificationService _notificationService;

        public ApplicationController()
        {
            _applicationService = new ApplicationService(_db);
            _matchingService = new MatchingService(_db);
            _notificationService = new NotificationService(_db);
        }

        private static readonly string[] AllStatuses =
        {
            ApplicationStatus.Applied, ApplicationStatus.Screening, ApplicationStatus.Shortlisted,
            ApplicationStatus.Interview, ApplicationStatus.Offer, ApplicationStatus.Hired,
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        };

        // =====================================================================
        // PHÍA ỨNG VIÊN
        // =====================================================================

        [HttpGet]
        [AuthorizeRole(UserRole.Candidate)]
        public ActionResult Apply(long jobId)
        {
            var candidate = GetCurrentCandidate();
            if (candidate == null) return RedirectToAction("Edit", "Candidate");

            var job = _db.jobs.Include(j => j.companies).FirstOrDefault(j => j.id == jobId);
            var guard = CheckCanApply(candidate, job);
            if (guard != null) return guard;

            var model = new ApplicationApplyViewModel { JobId = job.id };
            FillApplyViewModel(model, candidate, job);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole(UserRole.Candidate)]
        public ActionResult Apply(ApplicationApplyViewModel model)
        {
            var candidate = GetCurrentCandidate();
            if (candidate == null) return RedirectToAction("Edit", "Candidate");

            var job = _db.jobs.Include(j => j.companies).FirstOrDefault(j => j.id == model.JobId);
            var guard = CheckCanApply(candidate, job);
            if (guard != null) return guard;

            // CV phải thuộc về chính ứng viên này, không tin giá trị client gửi lên
            cvs cv = null;
            if (model.CvId.HasValue)
            {
                long cvId = model.CvId.Value;
                long candidateId = candidate.id;
                cv = _db.cvs.FirstOrDefault(c => c.id == cvId && c.candidate_id == candidateId);
                if (cv == null) ModelState.AddModelError("CvId", "CV không hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                FillApplyViewModel(model, candidate, job);
                return View(model);
            }

            var now = DateTime.Now;
            var app = new applications
            {
                job_id = job.id,
                candidate_id = candidate.id,
                cv_id = cv.id,
                cover_letter = string.IsNullOrWhiteSpace(model.CoverLetter) ? null : model.CoverLetter.Trim(),
                status = ApplicationStatus.Applied,
                applied_at = now,
                updated_at = now
            };
            var match = _matchingService.Calculate(job.id, candidate.id);
            app.match_score = match.Score;
            app.required_matched = match.RequiredMatched.HasValue ? (byte?)match.RequiredMatched.Value : null;
            app.required_total = match.RequiredTotal.HasValue ? (byte?)match.RequiredTotal.Value : null;

            // Thêm qua navigation để đơn + dòng lịch sử đầu tiên lưu trong cùng 1 SaveChanges (atomic)
            app.application_status_history.Add(new application_status_history
            {
                from_status = null,
                to_status = ApplicationStatus.Applied,
                changed_by = CurrentUserId,
                changed_at = now
            });
            _db.applications.Add(app);

            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Hầu như chỉ xảy ra khi bấm đúp: vi phạm UNIQUE(job_id, candidate_id)
                TempData["Error"] = "Không thể gửi đơn. Có thể bạn đã ứng tuyển tin này, hãy kiểm tra danh sách đơn.";
                return RedirectToAction("Index");
            }

            try
            {
                _notificationService.Create(job.posted_by, NotificationType.NewApplication,
                    "Có hồ sơ ứng tuyển mới", candidate.full_name + " đã ứng tuyển vị trí " + job.title + ".",
                    "/Application/Review/" + app.id, CurrentUserId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Failed to notify employer about application {0}: {1}", app.id, ex);
            }

            TempData["Success"] = "Đã gửi hồ sơ ứng tuyển thành công.";
            return RedirectToAction("Details", new { id = app.id });
        }

        [HttpGet]
        [AuthorizeRole(UserRole.Candidate)]
        public ActionResult Index(string status, int page = 1)
        {
            var candidate = GetCurrentCandidate();
            if (candidate == null) return RedirectToAction("Edit", "Candidate");

            long candidateId = candidate.id;
            var query = _db.applications.AsNoTracking().Where(a => a.candidate_id == candidateId);
            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.status == status);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)ApplicationPageSize);
            page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

            var rows = query
                .OrderByDescending(a => a.applied_at)
                .ThenByDescending(a => a.id)
                .Skip((page - 1) * ApplicationPageSize)
                .Take(ApplicationPageSize)
                .Select(a => new
                {
                    ApplicationId = a.id,
                    JobId = a.job_id,
                    JobTitle = a.jobs.title,
                    CompanyName = a.jobs.companies.name,
                    CvTitle = a.cvs.title,
                    Status = a.status,
                    AppliedAt = a.applied_at,
                    UpdatedAt = a.updated_at
                })
                .ToList();

            var model = new MyApplicationsViewModel
            {
                StatusFilter = status,
                StatusOptions = BuildStatusOptions(status),
                Pagination = BuildPagination("Index", null, status, null, page, totalPages),
                Items = rows.Select(r => new ApplicationListItemViewModel
                {
                    ApplicationId = r.ApplicationId,
                    JobId = r.JobId,
                    JobTitle = r.JobTitle,
                    CompanyName = r.CompanyName,
                    CvTitle = r.CvTitle,
                    Status = r.Status,
                    StatusLabel = ApplicationStatus.Label(r.Status),
                    AppliedAt = r.AppliedAt,
                    UpdatedAt = r.UpdatedAt,
                    CanWithdraw = ApplicationStatus.CanWithdraw(r.Status)
                }).ToList()
            };
            return View(model);
        }

        [AuthorizeRole(UserRole.Candidate)]
        public ActionResult Details(long id)
        {
            var candidate = GetCurrentCandidate();
            if (candidate == null) return RedirectToAction("Edit", "Candidate");

            long candidateId = candidate.id;
            var app = _db.applications
                .Include(a => a.jobs.companies)
                .Include(a => a.cvs)
                .Include(a => a.application_status_history)
                .FirstOrDefault(a => a.id == id && a.candidate_id == candidateId);
            if (app == null) return HttpNotFound();

            var model = new ApplicationDetailViewModel
            {
                ApplicationId = app.id,
                JobId = app.job_id,
                JobTitle = app.jobs.title,
                CompanyName = app.jobs.companies.name,
                CvTitle = app.cvs.title,
                CoverLetter = app.cover_letter,
                Status = app.status,
                StatusLabel = ApplicationStatus.Label(app.status),
                AppliedAt = app.applied_at,
                UpdatedAt = app.updated_at,
                CanWithdraw = ApplicationStatus.CanWithdraw(app.status),
                Match = new MatchResult
                {
                    Score = app.match_score,
                    RequiredMatched = app.required_matched.HasValue ? (int?)app.required_matched.Value : null,
                    RequiredTotal = app.required_total.HasValue ? (int?)app.required_total.Value : null,
                    HasCriteria = _db.job_skills.AsNoTracking().Any(skill => skill.job_id == app.job_id)
                },
                // Cố ý KHÔNG đưa recruiter_note và note của lịch sử: đó là ghi chú nội bộ của nhà tuyển dụng
                History = app.application_status_history
                    .OrderByDescending(h => h.changed_at)
                    .Select(h => new ApplicationHistoryItemViewModel
                    {
                        FromStatusLabel = h.from_status == null ? "" : ApplicationStatus.Label(h.from_status),
                        ToStatusLabel = ApplicationStatus.Label(h.to_status),
                        ChangedAt = h.changed_at
                    }).ToList()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole(UserRole.Candidate)]
        public ActionResult Withdraw(long id)
        {
            var candidate = GetCurrentCandidate();
            if (candidate == null) return RedirectToAction("Edit", "Candidate");

            long candidateId = candidate.id;
            var app = _db.applications.FirstOrDefault(a => a.id == id && a.candidate_id == candidateId);
            if (app == null) return HttpNotFound();

            if (_applicationService.Withdraw(app, CurrentUserId) == ApplicationStatusChangeResult.InvalidTransition)
            {
                TempData["Error"] = "Đơn này không thể rút ở trạng thái hiện tại.";
                return RedirectToAction("Details", new { id });
            }

            TempData["Success"] = "Đã rút đơn ứng tuyển.";
            return RedirectToAction("Index");
        }

        // =====================================================================
        // PHÍA NHÀ TUYỂN DỤNG
        // =====================================================================

        // GET: Application/ByJob?jobId=5&status=applied&sort=match_desc&page=1
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult ByJob(long jobId, string status = null, string sort = null, int page = 1)
        {
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();

            // Tin của công ty khác -> 404 (không lộ là tin có tồn tại)
            var job = _db.jobs.FirstOrDefault(j => j.id == jobId && j.company_id == companyId.Value);
            if (job == null) return HttpNotFound();

            if (!AllStatuses.Contains(status)) status = null;
            if (!ApplicationSort.All.Contains(sort)) sort = ApplicationSort.Newest;

            var all = _db.applications.AsNoTracking().Where(a => a.job_id == jobId);
            var counts = all.GroupBy(a => a.status)
                            .Select(g => new { Status = g.Key, Count = g.Count() })
                            .ToList();

            var query = status == null ? all : all.Where(a => a.status == status);
            int filteredCount = query.Count();
            int totalPages = (int)Math.Ceiling(filteredCount / (double)ApplicationPageSize);
            page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

            IOrderedQueryable<applications> orderedQuery = sort == ApplicationSort.MatchScoreDesc
                ? query.OrderBy(a => a.match_score.HasValue ? 0 : 1)
                    .ThenByDescending(a => a.match_score)
                    .ThenByDescending(a => a.applied_at)
                    .ThenByDescending(a => a.id)
                : query.OrderByDescending(a => a.applied_at)
                    .ThenByDescending(a => a.id);

            var rows = orderedQuery
                .Skip((page - 1) * ApplicationPageSize)
                .Take(ApplicationPageSize)
                .Select(a => new
                {
                    a.id,
                    a.status,
                    a.applied_at,
                    a.match_score,
                    a.required_matched,
                    a.required_total,
                    HasNote = a.recruiter_note != null,
                    a.candidates.full_name,
                    a.candidates.headline,
                    a.candidates.city,
                    a.candidates.total_experience_years
                }).ToList();

            bool hasJobCriteria = _db.job_skills.AsNoTracking().Any(skill => skill.job_id == jobId);
            var items = rows.Select(x => new ApplicantListItemViewModel
                {
                    ApplicationId = x.id,
                    CandidateName = x.full_name,
                    Headline = x.headline,
                    City = x.city,
                    TotalExperienceYears = x.total_experience_years,
                    Status = x.status,
                    StatusLabel = ApplicationStatus.Label(x.status),
                    AppliedAt = x.applied_at,
                    HasNote = x.HasNote,
                    Match = new MatchResult
                    {
                        Score = x.match_score,
                        RequiredMatched = x.required_matched.HasValue ? (int?)x.required_matched.Value : null,
                        RequiredTotal = x.required_total.HasValue ? (int?)x.required_total.Value : null,
                        HasCriteria = hasJobCriteria
                    }
                }).ToList();

            var vm = new JobApplicantsViewModel
            {
                JobId = job.id,
                JobTitle = job.title,
                TotalCount = counts.Sum(c => c.Count),
                CurrentStatus = status ?? "",
                SortFilter = sort,
                Pagination = BuildPagination("ByJob", jobId, status, sort, page, totalPages),
                Items = items
            };
            vm.StatusFilters.Add(new ApplicantStatusFilterViewModel
            {
                Value = "",
                Label = "Tất cả",
                Count = vm.TotalCount,
                IsActive = status == null
            });
            foreach (var s in AllStatuses)
            {
                vm.StatusFilters.Add(new ApplicantStatusFilterViewModel
                {
                    Value = s,
                    Label = ApplicationStatus.Label(s),
                    Count = counts.Where(c => c.Status == s).Select(c => c.Count).FirstOrDefault(),
                    IsActive = status == s
                });
            }
            return View(vm);
        }

        // GET: Application/Review/5   (id = application id)
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult Review(long id)
        {
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();

            var app = FindEmployerApplication(id, companyId.Value, withDetails: true);
            if (app == null) return HttpNotFound();

            var c = app.candidates;
            var calculatedMatch = _matchingService.Calculate(app.job_id, c.id);

            var skills = _db.candidate_skills
                .Where(cs => cs.candidate_id == c.id)
                .OrderByDescending(cs => cs.proficiency)
                .Select(cs => new { cs.skills.name, cs.proficiency, cs.years_experience })
                .ToList()
                .Select(x => new ApplicantSkillViewModel
                {
                    Name = x.name,
                    Proficiency = x.proficiency,
                    YearsExperience = x.years_experience
                }).ToList();

            var experiences = _db.candidate_experiences
                .Where(e => e.candidate_id == c.id)
                .OrderByDescending(e => e.start_date)
                .ToList()
                .Select(e => new ExperienceItemViewModel
                {
                    Id = e.id,
                    CompanyName = e.company_name,
                    JobTitle = e.job_title,
                    StartDate = e.start_date,
                    EndDate = e.end_date,
                    Description = e.description
                }).ToList();

            var educations = _db.candidate_educations
                .Where(e => e.candidate_id == c.id)
                .OrderByDescending(e => e.end_year)
                .ToList()
                .Select(e => new EducationItemViewModel
                {
                    Id = e.id,
                    SchoolName = e.school_name,
                    Major = e.major,
                    DegreeLabel = EducationLevel.Label(e.degree),
                    StartYear = e.start_year,
                    EndYear = e.end_year
                }).ToList();

            var history = _db.application_status_history
                .Where(h => h.application_id == app.id)
                .OrderByDescending(h => h.changed_at)
                .ToList()
                .Select(h => new ApplicantHistoryRowViewModel
                {
                    FromLabel = h.from_status == null ? "" : ApplicationStatus.Label(h.from_status),
                    ToLabel = ApplicationStatus.Label(h.to_status),
                    ChangedAt = h.changed_at
                }).ToList();

            var vm = new ApplicationReviewViewModel
            {
                Id = app.id,
                JobId = app.job_id,
                JobTitle = app.jobs.title,
                AppliedAt = app.applied_at,
                Status = app.status,
                StatusLabel = ApplicationStatus.Label(app.status),
                CoverLetter = app.cover_letter,
                CvTitle = app.cvs != null ? app.cvs.title : null,
                CandidateName = c.full_name,
                CandidateAvatarUrl = c.avatar_url,
                Email = c.users != null ? c.users.email : null,
                Phone = c.phone,
                City = c.city,
                Headline = c.headline,
                Summary = c.summary,
                TotalExperienceYears = c.total_experience_years,
                HighestEducationLabel = EducationLevel.Label(c.highest_education),
                ExpectedSalary = c.expected_salary,
                Skills = skills,
                Experiences = experiences,
                Educations = educations,
                Match = new MatchResult
                {
                    Score = app.match_score,
                    RequiredMatched = app.required_matched.HasValue ? (int?)app.required_matched.Value : null,
                    RequiredTotal = app.required_total.HasValue ? (int?)app.required_total.Value : null,
                    HasCriteria = calculatedMatch.HasCriteria,
                    MissingRequiredSkillNames = calculatedMatch.MissingRequiredSkillNames
                },
                NextStatuses = ApplicationStatus.NextOptions(app.status)
                    .Select(s => new ApplicantNextStatusViewModel
                    {
                        Value = s,
                        Label = ApplicationStatus.Label(s),
                        IsDanger = s == ApplicationStatus.Rejected
                    }).ToList(),
                RecruiterNote = app.recruiter_note,
                History = history
            };
            ViewBag.NoticeTypes = new SelectList(new[]
            {
                new { Value = NotificationType.Interview, Text = "Mời phỏng vấn" },
                new { Value = NotificationType.RecruiterMessage, Text = "Thông báo nhà tuyển dụng" }
            }, "Value", "Text");
            return View(vm);
        }

        // GET: Application/DownloadCv/5   (id = application id, KHÔNG phải cv id)
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult DownloadCv(long id)
        {
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();

            var app = FindEmployerApplication(id, companyId.Value, withDetails: true);
            if (app == null || app.cvs == null) return HttpNotFound();

            string physicalPath = Server.MapPath(app.cvs.file_url);
            if (!System.IO.File.Exists(physicalPath)) return HttpNotFound();

            string ext = Path.GetExtension(physicalPath).ToLowerInvariant();
            string contentType = ext == ".pdf" ? "application/pdf"
                               : ext == ".docx" ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                               : "application/msword";
            string safeTitle = string.Concat(app.cvs.title.Split(Path.GetInvalidFileNameChars()));
            return File(physicalPath, contentType, safeTitle + ext);
        }

        // POST: Application/ChangeStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult ChangeStatus(long id, string newStatus)
        {
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();

            var app = FindEmployerApplication(id, companyId.Value);
            if (app == null) return HttpNotFound();

            // Service kiểm tra transition trên status hiện tại trong DB và lưu history cùng application.
            if (_applicationService.ChangeEmployerStatus(app, newStatus, CurrentUserId)
                == ApplicationStatusChangeResult.InvalidTransition)
            {
                TempData["Error"] = "Không thể chuyển từ \"" + ApplicationStatus.Label(app.status)
                                  + "\" sang trạng thái này.";
                return RedirectToAction("Review", new { id });
            }

            try
            {
                var candidateUserId = _db.candidates.Where(c => c.id == app.candidate_id).Select(c => c.user_id).FirstOrDefault();
                _notificationService.Create(candidateUserId, NotificationType.ApplicationStatus,
                    "Cập nhật trạng thái hồ sơ", "Hồ sơ của bạn đã chuyển sang trạng thái: " + ApplicationStatus.Label(newStatus) + ".",
                    "/Application/Details/" + app.id, CurrentUserId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Failed to notify candidate about application {0}: {1}", app.id, ex);
            }

            TempData["Success"] = "Đã chuyển hồ sơ sang \"" + ApplicationStatus.Label(newStatus) + "\".";
            return RedirectToAction("Review", new { id });
        }

        // POST: Application/SaveNote
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult SaveNote(long id, string note)
        {
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();

            var app = FindEmployerApplication(id, companyId.Value);
            if (app == null) return HttpNotFound();

            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (note != null && note.Length > 2000)
            {
                TempData["Error"] = "Ghi chú tối đa 2000 ký tự.";
                return RedirectToAction("Review", new { id });
            }

            app.recruiter_note = note;
            app.updated_at = DateTime.Now;
            _db.SaveChanges();

            TempData["Success"] = "Đã lưu ghi chú nội bộ.";
            return RedirectToAction("Review", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken, AuthorizeRole(UserRole.Employer)]
        public ActionResult SendNotice(SendApplicationNoticeViewModel model)
        {
            if (model == null) return new HttpStatusCodeResult(400);
            long? companyId = GetEmployerCompanyId();
            if (companyId == null) return RedirectNoCompany();
            var app = FindEmployerApplication(model.ApplicationId, companyId.Value, withDetails: true);
            if (app == null) return HttpNotFound();

            model.Title = model.Title == null ? null : model.Title.Trim();
            model.Body = model.Body == null ? null : model.Body.Trim();
            if (string.IsNullOrWhiteSpace(model.Title) || model.Title.Length > 200 ||
                string.IsNullOrWhiteSpace(model.Body) || model.Body.Length > 1000 ||
                (model.Type != NotificationType.Interview && model.Type != NotificationType.RecruiterMessage))
            {
                TempData["Error"] = "Tiêu đề tối đa 200 ký tự, nội dung tối đa 1000 ký tự và loại thông báo phải hợp lệ.";
                return RedirectToAction("Review", new { id = model.ApplicationId });
            }

            string candidateLink = "/Application/Details/" + app.id;
            DateTime dayStart = DateTime.Today;
            int sentToday = _db.notifications.Count(n => n.link_url == candidateLink && n.created_at >= dayStart &&
                (n.type == NotificationType.Interview || n.type == NotificationType.RecruiterMessage));
            if (sentToday >= 10)
            {
                TempData["Error"] = "Đã đạt giới hạn 10 thông báo cho đơn này trong ngày.";
                return RedirectToAction("Review", new { id = model.ApplicationId });
            }

            try
            {
                _notificationService.Create(app.candidates.user_id, model.Type, model.Title, model.Body,
                    candidateLink, CurrentUserId);
                TempData["Success"] = "Đã gửi thông báo cho ứng viên.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Failed to send application notice {0}: {1}", app.id, ex);
                TempData["Error"] = "Không thể gửi thông báo lúc này.";
            }
            return RedirectToAction("Review", new { id = model.ApplicationId });
        }

        // =====================================================================
        // HELPER DÙNG CHUNG
        // =====================================================================

        // ---- helper phía ứng viên ----

        private candidates GetCurrentCandidate()
        {
            long userId = CurrentUserId.Value; // BaseController đã chặn người chưa đăng nhập
            return _db.candidates.FirstOrDefault(c => c.user_id == userId);
        }

        private static bool IsJobOpen(jobs job)
        {
            return job != null
                && job.status == JobStatus.Published
                && (!job.expires_at.HasValue || job.expires_at.Value > DateTime.Now)
                && !job.closed_by_admin
                && (job.reject_reason == null || job.reject_reason == string.Empty);
        }

        private static List<string> MissingProfileFields(candidates c)
        {
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(c.phone)) missing.Add("số điện thoại");
            if (string.IsNullOrWhiteSpace(c.city)) missing.Add("thành phố");
            return missing;
        }

        /// <summary>Trả về ActionResult chuyển hướng nếu KHÔNG đủ điều kiện ứng tuyển, null nếu hợp lệ.</summary>
        private ActionResult CheckCanApply(candidates candidate, jobs job)
        {
            if (!IsJobOpen(job))
            {
                TempData["Error"] = "Tin tuyển dụng không tồn tại hoặc đã ngừng nhận hồ sơ.";
                return RedirectToAction("Index", "SavedJob");
            }

            long candidateId = candidate.id;
            long jobId = job.id;
            if (_db.applications.Any(a => a.job_id == jobId && a.candidate_id == candidateId))
            {
                TempData["Error"] = "Bạn đã ứng tuyển tin này rồi.";
                return RedirectToAction("Index");
            }

            var missing = MissingProfileFields(candidate);
            if (missing.Count > 0)
            {
                TempData["Error"] = "Vui lòng bổ sung " + string.Join(", ", missing) + " trong hồ sơ trước khi ứng tuyển.";
                return RedirectToAction("Edit", "Candidate");
            }

            if (!_db.cvs.Any(c => c.candidate_id == candidateId))
            {
                TempData["Error"] = "Bạn cần tải lên ít nhất một CV trước khi ứng tuyển.";
                return RedirectToAction("Cvs", "Candidate");
            }

            return null;
        }

        private void FillApplyViewModel(ApplicationApplyViewModel model, candidates candidate, jobs job)
        {
            long candidateId = candidate.id;
            model.JobId = job.id;
            model.JobTitle = job.title;
            model.CompanyName = job.companies.name;
            model.HasCandidateSkills = _db.candidate_skills.AsNoTracking().Any(skill => skill.candidate_id == candidateId);
            model.Cvs = _db.cvs
                .Where(c => c.candidate_id == candidateId)
                .OrderByDescending(c => c.is_default)
                .ThenByDescending(c => c.uploaded_at)
                .Select(c => new CvOptionViewModel
                {
                    Id = c.id,
                    Title = c.title,
                    UploadedAt = c.uploaded_at,
                    IsDefault = c.is_default
                }).ToList();

            if (!model.CvId.HasValue)
            {
                var def = model.Cvs.FirstOrDefault(c => c.IsDefault) ?? model.Cvs.FirstOrDefault();
                if (def != null) model.CvId = def.Id;
            }
        }

        private static List<SelectListItem> BuildStatusOptions(string selected)
        {
            return AllStatuses.Select(s => new SelectListItem
            {
                Value = s,
                Text = ApplicationStatus.Label(s),
                Selected = s == selected
            }).ToList();
        }

        private static PaginationViewModel BuildPagination(string action, long? jobId, string status, string sort, int page, int totalPages)
        {
            var routeValues = new RouteValueDictionary();
            if (jobId.HasValue) routeValues["jobId"] = jobId.Value;
            if (!string.IsNullOrEmpty(status)) routeValues["status"] = status;
            if (!string.IsNullOrEmpty(sort)) routeValues["sort"] = sort;

            return new PaginationViewModel
            {
                Action = action,
                Controller = "Application",
                Page = page,
                TotalPages = totalPages,
                RouteValues = routeValues
            };
        }

        // ---- helper phía nhà tuyển dụng ----

        private long? GetEmployerCompanyId()
        {
            long userId = CurrentUserId.GetValueOrDefault();
            return _db.company_members
                .Where(m => m.user_id == userId)
                .Select(m => (long?)m.company_id)
                .FirstOrDefault();
        }

        // Điều kiện a.jobs.company_id == companyId chính là kiểm tra "đơn thuộc công ty mình"
        private applications FindEmployerApplication(long id, long companyId, bool withDetails = false)
        {
            IQueryable<applications> q = _db.applications;
            if (withDetails)
            {
                q = q.Include(a => a.jobs)
                     .Include(a => a.cvs)
                     .Include(a => a.candidates.users);
            }
            return q.FirstOrDefault(a => a.id == id && a.jobs.company_id == companyId);
        }

        private ActionResult RedirectNoCompany()
        {
            TempData["Error"] = "Tài khoản của bạn chưa thuộc công ty nào.";
            return RedirectToAction("Index", "Home");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
