using System;
using System.Data.Entity;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Home;

namespace recruitment_website.Services
{
    public class HomeService : IHomeService
    {
        private readonly recruitment_dbEntities _db;

        public HomeService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public HomePageViewModel GetStatistics()
        {
            var now = DateTime.Now;
            return new HomePageViewModel
            {
                ActiveJobCount = _db.jobs.AsNoTracking().Count(job => job.status == JobStatus.Published
                    && (!job.expires_at.HasValue || job.expires_at.Value >= now)),
                CompanyCount = _db.companies.AsNoTracking().Count(),
                CandidateCount = _db.candidates.AsNoTracking().Count()
            };
        }
    }
}
