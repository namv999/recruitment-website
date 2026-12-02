using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using recruitment_website.DAL;
using recruitment_website.Models.Home;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    [AllowAnonymous]
    public class HomeController : BaseController
    {
        public ActionResult Index()
        {
            using (var db = new recruitment_dbEntities())
            {
                IHomeService homeService = new HomeService(db);
                HomeIndexViewModel model = homeService.GetHomeIndexData();
                return View(model);
            }
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            return View(new ContactMessageViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Contact(ContactMessageViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                using (var db = new recruitment_dbEntities())
                {
                    INotificationService notificationService = new NotificationService(db);
                    notificationService.NotifyAdminsOfContact(model.Name, model.Email, model.Message);
                }

                TempData["ContactSuccess"] = "Cảm ơn bạn đã gửi phản hồi. Nội dung đã được chuyển đến ban quản trị.";
            }
            catch (Exception ex)
            {
                Trace.TraceError("Failed to submit contact message: {0}", ex);
                TempData["ContactError"] = "Chưa gửi được phản hồi. Vui lòng thử lại sau.";
            }

            return RedirectToAction("Contact");
        }

        [AllowAnonymous]
        public ActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View();
        }

    }
}
