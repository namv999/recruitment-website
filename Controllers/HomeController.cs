using System;
using System.Collections.Generic;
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
            ViewBag.Message = "Your contact page.";

            return View();
        }

        [AllowAnonymous]
        public ActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View();
        }

    }
}
