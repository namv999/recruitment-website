using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Filters;
using recruitment_website.Models.Admin;
using recruitment_website.Models.News;
using recruitment_website.Models.Notification;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    [AuthorizeRole(UserRole.Admin)]
    public class AdminController : BaseController
    {
        private const int PageSize = 20;
        private readonly recruitment_dbEntities _db = new recruitment_dbEntities();
        private readonly AdminJobService _adminJobService;
        private readonly INewsService _newsService;
        private readonly INotificationService _notificationService;

        public AdminController()
        {
            _adminJobService = new AdminJobService(_db);
            _newsService = new NewsService(_db);
            _notificationService = new NotificationService(_db);
        }

        [HttpGet]
        public ActionResult Notifications(int page = 1)
        {
            var result = _notificationService.GetAdminBroadcasts(CurrentUserId.Value, page, PageSize);
            ViewBag.ActiveTab = "Notifications";
            ViewBag.Title = "Thông báo chung";
            ViewBag.Subtitle = "Các thông báo đã gửi tới ứng viên và nhà tuyển dụng.";
            return View(new AdminNotificationsViewModel
            {
                Page = result.Page, PageSize = result.PageSize, Total = result.Total, Items = result.Items
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Broadcast(string targetRole, string title, string body)
        {
            targetRole = string.IsNullOrWhiteSpace(targetRole) ? null : targetRole.Trim();
            title = title == null ? null : title.Trim();
            body = body == null ? null : body.Trim();
            if (targetRole != null && targetRole != UserRole.Candidate && targetRole != UserRole.Employer)
                ModelState.AddModelError("targetRole", "Vai trò nhận không hợp lệ.");
            if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
                ModelState.AddModelError("title", "Tiêu đề bắt buộc và tối đa 200 ký tự.");
            if (string.IsNullOrWhiteSpace(body) || body.Length > 1000)
                ModelState.AddModelError("body", "Nội dung bắt buộc và tối đa 1000 ký tự.");
            if (!ModelState.IsValid)
            {
                var result = _notificationService.GetAdminBroadcasts(CurrentUserId.Value, 1, PageSize);
                ViewBag.ActiveTab = "Notifications";
                ViewBag.Title = "Thông báo chung";
                return View("Notifications", new AdminNotificationsViewModel
                {
                    Page = 1, PageSize = result.PageSize, Total = result.Total, Items = result.Items,
                    TargetRole = targetRole, Title = title, Body = body
                });
            }
            try
            {
                _notificationService.Broadcast(targetRole, title, body, null, CurrentUserId.Value);
                TempData["Success"] = "Đã gửi thông báo chung.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Failed to broadcast notification: {0}", ex);
                TempData["Error"] = "Không thể gửi thông báo lúc này.";
            }
            return RedirectToAction("Notifications");
        }

        [HttpGet]
        public ActionResult Index()
        {
            var model = new AdminDashboardViewModel
            {
                TotalUsers = _db.users.Count(u => u.role == UserRole.Candidate || u.role == UserRole.Employer),
                ActiveUsers = _db.users.Count(u => (u.role == UserRole.Candidate || u.role == UserRole.Employer)
                    && u.status == UserStatus.Active),
                PendingCompanies = _db.companies.Count(c => !c.is_verified),
                PendingJobs = _db.jobs.Count(j => j.status == JobStatus.Pending),
                TotalSkills = _db.skills.Count(s => s.is_active
                    && (s.category_id == null || s.skill_categories.is_active)),
                TotalJobCategories = _db.job_categories.Count(c => c.is_active)
            };
            return View(model);
        }

        [HttpGet]
        public ActionResult Users(string keyword, string role, string status, int page = 1)
        {
            var query = _db.users.AsNoTracking()
                .Where(u => u.role == UserRole.Candidate || u.role == UserRole.Employer);
            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(u => u.email.Contains(keyword.Trim()));
            if (role == UserRole.Candidate || role == UserRole.Employer)
                query = query.Where(u => u.role == role);
            if (status == UserStatus.Active || status == UserStatus.Inactive)
                query = query.Where(u => u.status == status);

            int total = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            int currentPage = Math.Min(Math.Max(1, page), totalPages);
            var model = new AdminUsersViewModel
            {
                Keyword = keyword,
                Role = role,
                Status = status,
                Page = currentPage,
                TotalItems = total,
                TotalPages = totalPages,
                Users = query.OrderByDescending(u => u.created_at).ThenBy(u => u.id)
                    .Skip((currentPage - 1) * PageSize).Take(PageSize)
                    .Select(u => new AdminUserItemViewModel
                    {
                        Id = u.id, Email = u.email, Role = u.role, Status = u.status,
                        CreatedAt = u.created_at, LastLoginAt = u.last_login_at,
                        CanChangeStatus = u.role != UserRole.Admin && u.id != (CurrentUserId ?? 0)
                    }).ToList()
            };
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleUserStatus(long id)
        {
            var user = _db.users.Find(id);
            if (user == null) return HttpNotFound();
            if (user.role == UserRole.Admin || id == CurrentUserId)
            {
                TempData["Error"] = "Không thể khóa tài khoản quản trị viên hoặc chính tài khoản đang đăng nhập.";
                return RedirectToAction("Users");
            }
            if (user.status != UserStatus.Active && user.status != UserStatus.Inactive)
            {
                TempData["Error"] = "Trạng thái tài khoản hiện tại không thể thay đổi tại đây.";
                return RedirectToAction("Users");
            }

            user.status = user.status == UserStatus.Active ? UserStatus.Inactive : UserStatus.Active;
            user.updated_at = DateTime.Now;
            _db.SaveChanges();
            TempData["Success"] = user.status == UserStatus.Active ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.";
            return RedirectToAction("Users");
        }

        [HttpGet]
        public ActionResult Companies(bool? verified)
        {
            var query = _db.companies.AsNoTracking().AsQueryable();
            if (verified.HasValue) query = query.Where(c => c.is_verified == verified.Value);
            return View(new AdminCompaniesViewModel
            {
                Verified = verified,
                Companies = query.OrderBy(c => c.is_verified).ThenBy(c => c.name)
                    .Select(c => new AdminCompanyItemViewModel
                    {
                        Id = c.id, Name = c.name, TaxCode = c.tax_code, City = c.city,
                        IsVerified = c.is_verified, JobCount = c.jobs.Count()
                    }).ToList()
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleCompanyVerification(long id)
        {
            var company = _db.companies.Find(id);
            if (company == null) return HttpNotFound();
            company.is_verified = !company.is_verified;
            company.updated_at = DateTime.Now;
            if (!company.is_verified)
            {
                foreach (var job in _db.jobs.Where(j => j.company_id == id && j.status == JobStatus.Published))
                {
                    job.status = JobStatus.Pending;
                    job.updated_at = DateTime.Now;
                }
            }
            _db.SaveChanges();
            TempData["Success"] = company.is_verified ? "Đã xác minh công ty." : "Đã gỡ xác minh công ty.";
            return RedirectToAction("Companies");
        }

        [HttpGet]
        public ActionResult Skills(string keyword, bool includeInactive = false)
        {
            IQueryable<skills> query = _db.skills.AsNoTracking();
            if (!includeInactive)
                query = query.Where(s => s.is_active && (s.category_id == null || s.skill_categories.is_active));
            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(s => s.name.Contains(keyword.Trim()));
            var model = new AdminSkillsViewModel
            {
                Keyword = keyword,
                Categories = SkillCategoryOptions(),
                IncludeInactive = includeInactive,
                Skills = query.OrderBy(s => s.name).Select(s => new AdminSkillItemViewModel
                {
                    Id = s.id, Name = s.name,
                    CategoryId = s.category_id,
                    CategoryName = s.skill_categories == null ? "Chưa phân nhóm" : s.skill_categories.name,
                    CandidateUsageCount = s.candidate_skills.Count(), JobUsageCount = s.job_skills.Count(),
                    IsActive = s.is_active,
                    IsAvailable = s.is_active && (s.category_id == null || s.skill_categories.is_active)
                }).ToList()
            };
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveSkill(AdminSkillFormViewModel model)
        {
            var skill = model.Id.HasValue ? _db.skills.Find(model.Id.Value) : new skills();
            if (skill == null) return HttpNotFound();

            if (model.CategoryId.HasValue)
            {
                var category = _db.skill_categories.Find(model.CategoryId.Value);
                bool keepingInactiveCategory = category != null && !category.is_active
                    && model.Id.HasValue && skill.category_id == category.id;
                if (category == null || (!category.is_active && !keepingInactiveCategory))
                    ModelState.AddModelError("CategoryId", "Nhóm kỹ năng đã ngừng sử dụng hoặc không tồn tại.");
            }
            string name = (model.Name ?? "").Trim();
            if (_db.skills.Any(s => s.name.ToLower() == name.ToLower() && (!model.Id.HasValue || s.id != model.Id.Value)))
                ModelState.AddModelError("Name", "Tên kỹ năng đã tồn tại.");
            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction("Skills", new { includeInactive = !skill.is_active });
            }

            skill.name = name;
            skill.category_id = model.CategoryId;
            skill.slug = UniqueSkillSlug(name, model.Id);
            if (!model.Id.HasValue)
            {
                skill.is_active = true;
                _db.skills.Add(skill);
            }
            _db.SaveChanges();
            TempData["Success"] = model.Id.HasValue ? "Đã cập nhật kỹ năng." : "Đã thêm kỹ năng.";
            return RedirectToAction("Skills", new { includeInactive = !skill.is_active });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteSkill(int id)
        {
            var skill = _db.skills.Find(id);
            if (skill == null) return HttpNotFound();
            skill.is_active = false;
            _db.SaveChanges();
            TempData["Success"] = "Đã ngừng sử dụng kỹ năng. Hồ sơ và tin đã liên kết vẫn được giữ nguyên.";
            return RedirectToAction("Skills");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RestoreSkill(int id)
        {
            var skill = _db.skills.Find(id);
            if (skill == null) return HttpNotFound();
            skill.is_active = true;
            _db.SaveChanges();
            TempData["Success"] = "Đã khôi phục kỹ năng.";
            return RedirectToAction("Skills", new { includeInactive = true });
        }

        [HttpGet]
        public ActionResult Categories(bool includeInactive = false)
        {
            return View(new AdminCategoriesViewModel
            {
                IncludeInactive = includeInactive,
                SkillCategories = _db.skill_categories.AsNoTracking()
                    .Where(c => includeInactive || c.is_active).OrderBy(c => c.name)
                    .Select(c => new AdminCategoryItemViewModel
                    {
                        Id = c.id, Name = c.name, UsageCount = c.skills.Count(), IsActive = c.is_active
                    }).ToList(),
                JobCategories = _db.job_categories.AsNoTracking()
                    .Where(c => includeInactive || c.is_active).OrderBy(c => c.name)
                    .Select(c => new AdminCategoryItemViewModel
                    {
                        Id = c.id, Name = c.name, UsageCount = c.jobs.Count(), IsActive = c.is_active
                    }).ToList()
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveSkillCategory(int? id, string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Length > 100) return InvalidCategory("Tên nhóm kỹ năng phải có từ 1 đến 100 ký tự.");
            if (_db.skill_categories.Any(c => c.name.ToLower() == name.ToLower() && (!id.HasValue || c.id != id.Value)))
                return InvalidCategory("Tên nhóm kỹ năng đã tồn tại.");
            var category = id.HasValue ? _db.skill_categories.Find(id.Value) : new skill_categories();
            if (category == null) return HttpNotFound();
            category.name = name;
            if (!id.HasValue)
            {
                category.is_active = true;
                _db.skill_categories.Add(category);
            }
            _db.SaveChanges();
            TempData["Success"] = "Đã lưu nhóm kỹ năng.";
            return RedirectToAction("Categories", new { includeInactive = !category.is_active });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteSkillCategory(int id)
        {
            var category = _db.skill_categories.Find(id);
            if (category == null) return HttpNotFound();
            category.is_active = false;
            _db.SaveChanges();
            TempData["Success"] = "Đã ngừng sử dụng nhóm. Các kỹ năng và liên kết hiện có vẫn được giữ nguyên.";
            return RedirectToAction("Categories");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RestoreSkillCategory(int id)
        {
            var category = _db.skill_categories.Find(id);
            if (category == null) return HttpNotFound();
            category.is_active = true;
            _db.SaveChanges();
            TempData["Success"] = "Đã khôi phục nhóm kỹ năng.";
            return RedirectToAction("Categories", new { includeInactive = true });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveJobCategory(int? id, string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Length > 150) return InvalidCategory("Tên ngành nghề phải có từ 1 đến 150 ký tự.");
            if (_db.job_categories.Any(c => c.name.ToLower() == name.ToLower() && (!id.HasValue || c.id != id.Value)))
                return InvalidCategory("Tên ngành nghề đã tồn tại.");
            var category = id.HasValue ? _db.job_categories.Find(id.Value) : new job_categories();
            if (category == null) return HttpNotFound();
            category.name = name;
            category.slug = UniqueJobCategorySlug(name, id);
            if (!id.HasValue)
            {
                category.is_active = true;
                _db.job_categories.Add(category);
            }
            _db.SaveChanges();
            TempData["Success"] = "Đã lưu danh mục ngành nghề.";
            return RedirectToAction("Categories", new { includeInactive = !category.is_active });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteJobCategory(int id)
        {
            var category = _db.job_categories.Find(id);
            if (category == null) return HttpNotFound();
            category.is_active = false;
            _db.SaveChanges();
            TempData["Success"] = "Đã ngừng sử dụng danh mục. Tin tuyển dụng hiện có vẫn giữ nguyên ngành nghề.";
            return RedirectToAction("Categories");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RestoreJobCategory(int id)
        {
            var category = _db.job_categories.Find(id);
            if (category == null) return HttpNotFound();
            category.is_active = true;
            _db.SaveChanges();
            TempData["Success"] = "Đã khôi phục danh mục ngành nghề.";
            return RedirectToAction("Categories", new { includeInactive = true });
        }

        [HttpGet]
        public ActionResult PendingJobs()
        {
            var model = new AdminJobsViewModel
            {
                Jobs = _db.jobs.AsNoTracking().Where(j => j.status == JobStatus.Pending)
                    .OrderBy(j => j.created_at).Select(j => new AdminJobItemViewModel
                    {
                        Id = j.id, Title = j.title, CompanyName = j.companies.name,
                        CreatedAt = j.created_at, ApplicationCount = j.applications.Count(),
                        Status = j.status, ClosedByAdmin = j.closed_by_admin
                    }).ToList()
            };
            return View(model);
        }

        [HttpGet]
        public ActionResult Jobs(string status, string keyword, int page = 1)
        {
            var allowedStatuses = new[] { JobStatus.Published, JobStatus.Paused, JobStatus.Closed, JobStatus.Pending };
            IQueryable<jobs> query = _db.jobs.AsNoTracking().Where(j => allowedStatuses.Contains(j.status));
            if (allowedStatuses.Contains(status)) query = query.Where(j => j.status == status);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                query = query.Where(j => j.title.Contains(keyword) || j.companies.name.Contains(keyword));
            }

            int total = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            int currentPage = Math.Min(Math.Max(1, page), totalPages);
            return View(new AdminJobsViewModel
            {
                Status = status,
                Keyword = keyword,
                Page = currentPage,
                TotalPages = totalPages,
                TotalItems = total,
                Jobs = query.OrderByDescending(j => j.created_at).ThenByDescending(j => j.id)
                    .Skip((currentPage - 1) * PageSize).Take(PageSize)
                    .Select(j => new AdminJobItemViewModel
                    {
                        Id = j.id,
                        Title = j.title,
                        CompanyName = j.companies.name,
                        CreatedAt = j.created_at,
                        ApplicationCount = j.applications.Count(),
                        Status = j.status,
                        ClosedByAdmin = j.closed_by_admin
                    }).ToList()
            });
        }

        [HttpPost, AuthorizeRole(UserRole.Admin), ValidateAntiForgeryToken]
        public ActionResult CloseJob(long id, string reason)
        {
            long? employerUserId = _db.jobs.Where(j => j.id == id).Select(j => (long?)j.posted_by).FirstOrDefault();
            var result = _adminJobService.CloseJob(id, reason);
            if (result == AdminJobActionResult.NotFound) return HttpNotFound();

            if (result == AdminJobActionResult.InvalidReason)
                TempData["Error"] = "Lý do đóng tin phải có từ 10 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối.";
            else if (result == AdminJobActionResult.InvalidState)
                TempData["Error"] = "Chỉ có thể đóng tin đang tuyển hoặc tạm dừng.";
            else
            {
                string notificationBody = "Tin tuyển dụng đã được Admin đóng. Lý do: " + (reason ?? string.Empty).Trim();
                bool notified = employerUserId.HasValue && TryNotifyJobOwner(
                    employerUserId.Value, NotificationType.JobClosed, notificationBody, "/Job/MyJobs", id);
                TempData[notified ? "Success" : "Error"] = notified
                    ? "Đã đóng tin và gửi lý do cho nhà tuyển dụng."
                    : "Đã đóng tin nhưng chưa gửi được thông báo cho nhà tuyển dụng.";
            }
            return RedirectToAction("Jobs");
        }

        [HttpPost, AuthorizeRole(UserRole.Admin), ValidateAntiForgeryToken]
        public ActionResult RejectJob(long id, string reason)
        {
            long? employerUserId = _db.jobs.Where(j => j.id == id).Select(j => (long?)j.posted_by).FirstOrDefault();
            var result = _adminJobService.RejectJob(id, reason);
            if (result == AdminJobActionResult.NotFound) return HttpNotFound();
            if (result == AdminJobActionResult.Success && employerUserId.HasValue)
                TryNotifyJobOwner(employerUserId.Value, NotificationType.JobRejected,
                    "Tin tuyển dụng bị từ chối. Lý do: " + (reason ?? "").Trim(), "/Job/Edit/" + id, id);

            switch (result)
            {
                case AdminJobActionResult.InvalidReason:
                    TempData["Error"] = "Lý do từ chối phải có từ 10 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối.";
                    break;
                case AdminJobActionResult.InvalidState:
                    TempData["Error"] = "Chỉ có thể từ chối tin đang chờ duyệt.";
                    break;
                default:
                    TempData["Success"] = "Đã từ chối tin và gửi lý do cho nhà tuyển dụng.";
                    break;
            }
            return RedirectToAction("PendingJobs");
        }

        [HttpPost, AuthorizeRole(UserRole.Admin), ValidateAntiForgeryToken]
        public ActionResult ReopenJob(long id)
        {
            var result = _adminJobService.ReopenJob(id);
            if (result == AdminJobActionResult.NotFound) return HttpNotFound();

            switch (result)
            {
                case AdminJobActionResult.Expired:
                    TempData["Error"] = "Tin đã quá hạn, không thể mở lại.";
                    break;
                case AdminJobActionResult.InvalidState:
                    TempData["Error"] = "Chỉ có thể mở lại tin đã đóng bởi Admin.";
                    break;
                default:
                    TempData["Success"] = "Đã mở lại tin tuyển dụng.";
                    break;
            }
            return RedirectToAction("Jobs");
        }

        [HttpGet]
        public ActionResult News(string status, string keyword, int page = 1)
        {
            ViewBag.ActiveTab = "News";
            ViewBag.Title = "Quản lý tin tức";
            ViewBag.Subtitle = "Tạo, cập nhật và quản lý trạng thái bài viết thị trường lao động.";
            return View(_newsService.GetAdminNews(status, keyword, page));
        }

        [HttpGet]
        public ActionResult CreateNews()
        {
            ViewBag.Title = "Tạo bài viết";
            return View("NewsForm", new NewsFormViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CreateNews(NewsFormViewModel model)
        {
            AddCoverImageValidation(model);
            if (!ModelState.IsValid)
            {
                ViewBag.Title = "Tạo bài viết";
                return View("NewsForm", model);
            }

            string coverUrl = null;
            try
            {
                if (model.CoverImage != null && model.CoverImage.ContentLength > 0)
                    coverUrl = NewsCoverStorage.Save(model.CoverImage, Server);
                _newsService.Create(model, CurrentUserId.Value, coverUrl);
                TempData["Success"] = "Đã tạo bài viết ở trạng thái bản nháp.";
                return RedirectToAction("News");
            }
            catch (DbUpdateException)
            {
                if (coverUrl != null) NewsCoverStorage.DeleteOwned(coverUrl, Server);
                ModelState.AddModelError("", "Không thể lưu bài viết, vui lòng thử lại.");
            }
            catch (IOException)
            {
                ModelState.AddModelError("CoverImage", "Không thể lưu ảnh bìa.");
            }

            ViewBag.Title = "Tạo bài viết";
            return View("NewsForm", model);
        }

        [HttpGet]
        public ActionResult EditNews(long id)
        {
            var model = _newsService.GetForEdit(id);
            if (model == null) return HttpNotFound();
            ViewBag.Title = "Sửa bài viết";
            return View("NewsForm", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult EditNews(long id, NewsFormViewModel model)
        {
            var existing = _newsService.GetForEdit(id);
            if (existing == null) return HttpNotFound();
            model.Id = id;
            model.CoverImageUrl = existing.CoverImageUrl;
            AddCoverImageValidation(model);
            if (!ModelState.IsValid)
            {
                ViewBag.Title = "Sửa bài viết";
                return View("NewsForm", model);
            }

            string coverUrl = null;
            try
            {
                if (model.CoverImage != null && model.CoverImage.ContentLength > 0)
                    coverUrl = NewsCoverStorage.Save(model.CoverImage, Server);
                if (!_newsService.Update(model, coverUrl))
                {
                    if (coverUrl != null) NewsCoverStorage.DeleteOwned(coverUrl, Server);
                    return HttpNotFound();
                }
                TempData["Success"] = "Đã cập nhật bài viết.";
                return RedirectToAction("News");
            }
            catch (DbUpdateException)
            {
                if (coverUrl != null) NewsCoverStorage.DeleteOwned(coverUrl, Server);
                ModelState.AddModelError("", "Không thể lưu bài viết, vui lòng thử lại.");
            }
            catch (IOException)
            {
                ModelState.AddModelError("CoverImage", "Không thể lưu ảnh bìa.");
            }

            ViewBag.Title = "Sửa bài viết";
            return View("NewsForm", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ChangeNewsStatus(long id, string newStatus)
        {
            var result = _newsService.ChangeStatus(id, newStatus);
            if (result == NewsActionResult.NotFound) return HttpNotFound();
            if (result == NewsActionResult.InvalidStatus)
                TempData["Error"] = "Trạng thái bài viết không hợp lệ.";
            else
                TempData["Success"] = "Đã cập nhật trạng thái bài viết.";
            return RedirectToAction("News");
        }

        private void AddCoverImageValidation(NewsFormViewModel model)
        {
            string error = NewsCoverStorage.Validate(model.CoverImage);
            if (error != null) ModelState.AddModelError("CoverImage", error);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ApproveJob(long id)
        {
            var job = _db.jobs.Find(id);
            if (job == null) return HttpNotFound();
            if (job.status != JobStatus.Pending)
            {
                TempData["Error"] = "Tin không còn ở trạng thái chờ duyệt.";
                return RedirectToAction("PendingJobs");
            }
            if (!job.companies.is_verified)
            {
                TempData["Error"] = "Cần xác minh công ty trước khi duyệt tin.";
                return RedirectToAction("PendingJobs");
            }
            job.status = JobStatus.Published;
            job.published_at = DateTime.Now;
            job.updated_at = DateTime.Now;
            _db.SaveChanges();
            TryNotifyJobOwner(job.posted_by, NotificationType.JobApproved, "Tin tuyển dụng đã được duyệt.", "/Job/Details/" + id, id);
            TempData["Success"] = "Đã duyệt và đăng tin tuyển dụng.";
            return RedirectToAction("PendingJobs");
        }

        private SelectList SkillCategoryOptions(int? selected = null)
        {
            var categories = _db.skill_categories.AsNoTracking().OrderBy(c => c.name)
                .Select(c => new { c.id, c.name, c.is_active }).ToList()
                .Select(c => new
                {
                    c.id,
                    name = c.is_active ? c.name : c.name + " (Ngừng sử dụng)"
                }).ToList();
            return new SelectList(categories, "id", "name", selected);
        }

        private bool TryNotifyJobOwner(long employerUserId, string type, string body, string link, long jobId)
        {
            try
            {
                _notificationService.Create(employerUserId, type,
                    type == NotificationType.JobApproved ? "Tin đã được duyệt" :
                    type == NotificationType.JobRejected ? "Tin bị từ chối" : "Tin đã được Admin đóng",
                    body, link, CurrentUserId);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Failed to notify employer about job {0}: {1}", jobId, ex);
                return false;
            }
        }

        private string UniqueSkillSlug(string name, int? currentId)
        {
            string baseSlug = SlugHelper.ToSlug(name, 90);
            string candidate = baseSlug;
            int suffix = 2;
            while (_db.skills.Any(s => s.slug == candidate && (!currentId.HasValue || s.id != currentId.Value)))
            {
                string ending = "-" + suffix++;
                candidate = baseSlug.Substring(0, Math.Min(baseSlug.Length, 100 - ending.Length)) + ending;
            }
            return candidate;
        }

        private string UniqueJobCategorySlug(string name, int? currentId)
        {
            string baseSlug = SlugHelper.ToSlug(name, 90);
            string candidate = baseSlug;
            int suffix = 2;
            while (_db.job_categories.Any(c => c.slug == candidate && (!currentId.HasValue || c.id != currentId.Value)))
            {
                string ending = "-" + suffix++;
                candidate = baseSlug.Substring(0, Math.Min(baseSlug.Length, 100 - ending.Length)) + ending;
            }
            return candidate;
        }

        private ActionResult InvalidCategory(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction("Categories");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
