using System;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Filters;
using recruitment_website.Models.Job;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    public class JobController : BaseController
    {
        private readonly recruitment_dbEntities _db = new recruitment_dbEntities();
        private readonly IJobService _jobService;

        public JobController()
        {
            _jobService = new JobService(_db);
        }

        // GET: /Job?Keyword=...&CategoryId=...&City=...&Level=...&EmploymentType=...&SalaryMin=...&SalaryMax=...&Page=...
        // Công khai: khách chưa đăng nhập vẫn xem được danh sách.
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index(JobSearchViewModel model)
        {
            if (model == null) model = new JobSearchViewModel();

            _jobService.Search(model, CurrentUserId, CurrentUserRole);
            return View(model);
        }

        // GET: /Job/Details/5
        // Công khai với tin đang tuyển. Tin chưa công khai chỉ chủ tin / Admin xem được (còn lại trả 404).
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Details(long id)
        {
            var model = _jobService.GetDetail(id, CurrentUserId, CurrentUserRole);
            if (model == null) return HttpNotFound();

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Suggest(string q)
        {
            SetNoStore();
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            if (q == null || q.Length < 2 || q.Length > 60)
                return Json(new object[0], JsonRequestBehavior.AllowGet);

            var results = _jobService.Suggest(q).Select(item => new
            {
                id = item.Id,
                title = item.Title,
                company = item.Company,
                city = item.City,
                salary = item.Salary,
                url = Url.Action("Details", "Job", new { id = item.Id })
            }).ToList();
            return Json(results, JsonRequestBehavior.AllowGet);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Preview(long id)
        {
            SetNoStore();
            var item = _jobService.GetPublicPreview(id);
            if (item == null) return HttpNotFound();

            string coverUrl = string.IsNullOrWhiteSpace(item.CoverUrl) ? null : Url.Content(item.CoverUrl);
            if (!Url.IsLocalUrl(coverUrl)) coverUrl = null;
            return Json(new
            {
                id = item.Id,
                title = item.Title,
                company = item.Company,
                city = item.City,
                salary = item.Salary,
                level = item.Level,
                employmentType = item.EmploymentType,
                workMode = item.WorkMode,
                expiresAt = item.ExpiresAt.HasValue ? item.ExpiresAt.Value.ToString("dd/MM/yyyy") : null,
                summary = item.Summary,
                skills = item.Skills,
                coverUrl,
                url = Url.Action("Details", "Job", new { id = item.Id })
            }, JsonRequestBehavior.AllowGet);
        }

        private void SetNoStore()
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddYears(-1));
        }

        // GET: /Job/Create
        [AuthorizeRole(UserRole.Employer)]
        [HttpGet]
        public ActionResult Create()
        {
            if (!_jobService.GetCompanyId(CurrentUserId.Value).HasValue)
            {
                TempData["Error"] = "Tài khoản của bạn chưa thuộc công ty nào nên chưa thể đăng tin.";
                return RedirectToAction("Index");
            }

            var model = new JobCreateViewModel();
            _jobService.LoadFormOptions(model);
            return View(model);
        }

        // POST: /Job/Create
        [AuthorizeRole(UserRole.Employer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(JobCreateViewModel model)
        {
            long userId = CurrentUserId.Value;
            model.CoverImageUrl = null;

            if (!_jobService.GetCompanyId(userId).HasValue)
            {
                TempData["Error"] = "Tài khoản của bạn chưa thuộc công ty nào nên chưa thể đăng tin.";
                return RedirectToAction("Index");
            }

            if (model.CategoryId.HasValue && !_jobService.CategoryExists(model.CategoryId.Value))
                ModelState.AddModelError("CategoryId", "Ngành nghề đã ngừng sử dụng hoặc không tồn tại.");

            string skillCriteriaError;
            if (!_jobService.ValidateSkillCriteria(model, null, out skillCriteriaError))
                ModelState.AddModelError("SkillCriteria", skillCriteriaError);

            string coverError = CompanyLogoStorage.ValidateJobCover(model.CoverImage);
            if (coverError != null) ModelState.AddModelError("CoverImage", coverError);

            string galleryError = _jobService.ValidateGalleryChange(model, null);
            if (galleryError != null) ModelState.AddModelError("GalleryImages", galleryError);

            if (!ModelState.IsValid)
            {
                _jobService.LoadFormOptions(model); // dropdown không được POST về nên phải nạp lại
                return View(model);
            }

            try
            {
                _jobService.Create(model, userId, Server);
                TempData["Success"] = "Đã gửi tin tuyển dụng. Tin sẽ hiển thị công khai sau khi Admin duyệt.";
                return RedirectToAction("MyJobs");
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError("", ex.Message);
                _jobService.LoadFormOptions(model);
                return View(model);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi lưu tin, vui lòng thử lại.");
                _jobService.LoadFormOptions(model);
                return View(model);
            }
            catch (IOException)
            {
                ModelState.AddModelError("GalleryImages", "Không thể lưu ảnh. Vui lòng thử lại.");
                _jobService.LoadFormOptions(model);
                return View(model);
            }
        }

        // GET: /Job/Edit/5
        [AuthorizeRole(UserRole.Employer)]
        [HttpGet]
        public ActionResult Edit(long id)
        {
            var model = _jobService.GetForEdit(id, CurrentUserId.Value);
            if (model == null) return HttpNotFound(); // không tồn tại hoặc không thuộc công ty của bạn

            if (model.ClosedByAdmin)
            {
                TempData["Error"] = "Tin đã bị quản trị viên đóng, vui lòng liên hệ Admin";
                return RedirectToAction("MyJobs");
            }

            if (!JobStatus.IsEditable(model.CurrentStatus))
            {
                TempData["Error"] = "Tin đã đóng hoặc hết hạn nên không thể chỉnh sửa.";
                return RedirectToAction("Details", new { id });
            }

            return View(model);
        }

        // POST: /Job/Edit
        [AuthorizeRole(UserRole.Employer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(JobEditViewModel model)
        {
            long userId = CurrentUserId.Value;

            // Đọc lại từ DB để kiểm tra quyền + trạng thái thật (không tin giá trị hidden field gửi lên)
            var current = _jobService.GetForEdit(model.Id, userId);
            if (current == null) return HttpNotFound();

            if (current.ClosedByAdmin)
            {
                TempData["Error"] = "Tin đã bị quản trị viên đóng, vui lòng liên hệ Admin";
                return RedirectToAction("MyJobs");
            }

            if (!JobStatus.IsEditable(current.CurrentStatus))
            {
                TempData["Error"] = "Tin đã đóng hoặc hết hạn nên không thể chỉnh sửa.";
                return RedirectToAction("Details", new { id = model.Id });
            }

            model.CurrentStatus = current.CurrentStatus;
            model.CoverImageUrl = current.CoverImageUrl;
            model.WillBeReviewedAgain = current.WillBeReviewedAgain;
            model.RejectReason = current.RejectReason;
            model.ClosedByAdmin = current.ClosedByAdmin;

            if (model.CategoryId.HasValue && !_jobService.CategoryExists(model.CategoryId.Value, model.Id))
                ModelState.AddModelError("CategoryId", "Ngành nghề đã ngừng sử dụng hoặc không tồn tại.");

            string skillCriteriaError;
            if (!_jobService.ValidateSkillCriteria(model, model.Id, out skillCriteriaError))
                ModelState.AddModelError("SkillCriteria", skillCriteriaError);

            string coverError = CompanyLogoStorage.ValidateJobCover(model.CoverImage);
            if (coverError != null) ModelState.AddModelError("CoverImage", coverError);

            string galleryError = _jobService.ValidateGalleryChange(model, model.Id);
            if (galleryError != null) ModelState.AddModelError("GalleryImages", galleryError);

            if (!ModelState.IsValid)
            {
                _jobService.LoadFormOptions(model, model.Id);
                return View(model);
            }

            try
            {
                string newStatus = _jobService.Update(model, userId, Server);
                if (newStatus == null) return HttpNotFound();

                TempData["Success"] = newStatus == JobStatus.Pending
                    ? "Đã cập nhật tin. Tin đang chờ Admin duyệt."
                    : "Đã cập nhật tin.";
                return RedirectToAction("Details", new { id = model.Id });
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError("", ex.Message);
                model.CoverImageUrl = current.CoverImageUrl;
                _jobService.LoadFormOptions(model, model.Id);
                return View(model);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi lưu tin, vui lòng thử lại.");
                model.CoverImageUrl = current.CoverImageUrl;
                _jobService.LoadFormOptions(model, model.Id);
                return View(model);
            }
            catch (IOException)
            {
                ModelState.AddModelError("GalleryImages", "Không thể lưu ảnh. Vui lòng thử lại.");
                model.CoverImageUrl = current.CoverImageUrl;
                _jobService.LoadFormOptions(model, model.Id);
                return View(model);
            }
        }

        // GET: /Job/MyJobs — quản lý tin của công ty mình
        [AuthorizeRole(UserRole.Employer)]
        [HttpGet]
        public ActionResult MyJobs()
        {
            var model = _jobService.GetMyJobs(CurrentUserId.Value);
            return View(model);
        }

        // POST: /Job/Pause/5
        [AuthorizeRole(UserRole.Employer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pause(long id)
        {
            return HandleStatusChange(_jobService.Pause(id, CurrentUserId.Value), "Đã tạm dừng tin tuyển dụng.");
        }

        // POST: /Job/Resume/5
        [AuthorizeRole(UserRole.Employer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Resume(long id)
        {
            return HandleStatusChange(_jobService.Resume(id, CurrentUserId.Value), "Tin tuyển dụng đã hiển thị công khai trở lại.");
        }

        // POST: /Job/Close/5
        [AuthorizeRole(UserRole.Employer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Close(long id)
        {
            return HandleStatusChange(_jobService.Close(id, CurrentUserId.Value), "Đã đóng tin tuyển dụng.");
        }

        private ActionResult HandleStatusChange(StatusChangeResult result, string successMessage)
        {
            switch (result)
            {
                case StatusChangeResult.NotFound:
                    return HttpNotFound();

                case StatusChangeResult.InvalidState:
                    TempData["Error"] = "Không thể thực hiện thao tác này với trạng thái hiện tại của tin.";
                    break;

                case StatusChangeResult.AdminClosed:
                    TempData["Error"] = "Tin đã bị quản trị viên đóng, vui lòng liên hệ Admin";
                    break;

                default:
                    TempData["Success"] = successMessage;
                    break;
            }
            return RedirectToAction("MyJobs");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
