using System;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.Filters;
using recruitment_website.Models.Notification;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    [AuthorizeRole(UserRole.Admin, UserRole.Employer, UserRole.Candidate)]
    public class NotificationController : BaseController
    {
        private readonly INotificationService _service = new NotificationService();

        [HttpGet]
        public ActionResult Index(int page = 1)
        {
            var result = _service.GetPage(CurrentUserId.Value, CurrentUserRole, page, 20);
            return View(new NotificationIndexViewModel
            {
                Page = result.Page, PageSize = result.PageSize, Total = result.Total, Items = result.Items
            });
        }

        [HttpGet]
        public ActionResult Summary()
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddYears(-1));
            var items = _service.GetLatest(CurrentUserId.Value, CurrentUserRole, 8).Select(item => new
            {
                id = item.Id, title = item.Title, body = item.Body,
                link = Url.IsLocalUrl(item.LinkUrl) ? item.LinkUrl : null,
                type = item.Type, isRead = item.IsRead, createdAt = item.CreatedAt.ToString("dd/MM/yyyy HH:mm")
            });
            return Json(new { unread = _service.UnreadCount(CurrentUserId.Value, CurrentUserRole), items }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult MarkRead(long id)
        {
            return Json(new { ok = _service.MarkRead(CurrentUserId.Value, CurrentUserRole, id) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult MarkAllRead()
        {
            _service.MarkAllRead(CurrentUserId.Value, CurrentUserRole);
            return Json(new { ok = true });
        }
    }
}
