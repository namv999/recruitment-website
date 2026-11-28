using System.Web.Mvc;
using recruitment_website.DAL;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    [AllowAnonymous]
    public class NewsController : BaseController
    {
        [HttpGet]
        public ActionResult Index(int page = 1)
        {
            using (var db = new recruitment_dbEntities())
            {
                var service = new NewsService(db);
                return View(service.GetPublicNews(page));
            }
        }

        [HttpGet]
        public ActionResult Details(long id)
        {
            using (var db = new recruitment_dbEntities())
            {
                var service = new NewsService(db);
                var model = service.GetPublicNewsDetail(id);
                if (model == null) return HttpNotFound();
                return View(model);
            }
        }
    }
}
