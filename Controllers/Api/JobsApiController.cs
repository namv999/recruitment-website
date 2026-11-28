using System.Web.Http;
using recruitment_website.DAL;
using recruitment_website.Services;

namespace recruitment_website.Controllers.Api
{
    public class JobsApiController : ApiController
    {
        private readonly recruitment_dbEntities _db = new recruitment_dbEntities();
        private readonly PublicApiService _service;

        public JobsApiController()
        {
            _service = new PublicApiService(_db);
        }

        [HttpGet]
        public IHttpActionResult Get(
            long? id = null,
            string keyword = null,
            int? categoryId = null,
            string city = null,
            string level = null,
            string employmentType = null,
            string workMode = null,
            int? salaryMin = null,
            int page = 1,
            int pageSize = 10)
        {
            if (id.HasValue)
            {
                var detail = _service.GetJob(id.Value);
                return detail == null ? (IHttpActionResult)NotFound() : Ok(detail);
            }

            return Ok(_service.GetJobs(keyword, categoryId, city, level, employmentType,
                workMode, salaryMin, page, pageSize));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
