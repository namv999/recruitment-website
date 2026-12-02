using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Job;
using recruitment_website.Models.Home;
using recruitment_website.Models.News;

namespace recruitment_website.Services
{
    public class HomeService : IHomeService
    {
        private readonly recruitment_dbEntities _db;

        public HomeService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public HomeIndexViewModel GetHomeIndexData()
        {
            var now = DateTime.Now;
            var latestJobs = _db.jobs
                .AsNoTracking()
                .Where(job => job.status == JobStatus.Published
                    && (!job.expires_at.HasValue || job.expires_at.Value >= now))
                .Where(job => !job.closed_by_admin && (job.reject_reason == null || job.reject_reason == string.Empty))
                .OrderByDescending(job => job.published_at)
                .ThenByDescending(job => job.id)
                .Take(6)
                .Select(job => new JobCardViewModel
                {
                    Id = job.id,
                    Title = job.title,
                    CompanyName = job.companies.name,
                    CompanyLogoUrl = job.companies.logo_url,
                    CoverImageUrl = job.cover_image_url,
                    City = job.city,
                    EmploymentType = job.employment_type,
                    Level = job.level,
                    WorkMode = job.work_mode,
                    SalaryMin = job.salary_min,
                    SalaryMax = job.salary_max,
                    Currency = job.currency,
                    PublishedAt = job.published_at
                })
                .ToList();

            // Load the skills for all six cards in one batch, then keep the three highest-weight skills per job.
            var jobIds = latestJobs.Select(job => job.Id).ToList();
            var skillRows = jobIds.Count == 0
                ? new List<HomeJobSkillRow>()
                : _db.job_skills
                    .AsNoTracking()
                    .Where(skill => jobIds.Contains(skill.job_id))
                    .OrderByDescending(skill => skill.weight)
                    .ThenBy(skill => skill.skills.name)
                    .Select(skill => new
                    {
                        JobId = skill.job_id,
                        Name = skill.skills.name
                    })
                    .ToList()
                    .Select(skill => new HomeJobSkillRow { JobId = skill.JobId, Name = skill.Name })
                    .ToList();

            var skillsByJob = skillRows
                .GroupBy(skill => skill.JobId)
                .ToDictionary(group => group.Key, group => group.Take(3).Select(skill => skill.Name).ToList());
            foreach (var job in latestJobs)
            {
                List<string> skillNames;
                if (skillsByJob.TryGetValue(job.Id, out skillNames))
                    job.SkillNames = skillNames;
            }

            var topCategories = _db.jobs
                .AsNoTracking()
                .Where(job => job.status == JobStatus.Published
                    && (!job.expires_at.HasValue || job.expires_at.Value >= now)
                    && !job.closed_by_admin && (job.reject_reason == null || job.reject_reason == string.Empty)
                    && job.category_id.HasValue && job.job_categories.is_active)
                .GroupBy(job => new { Id = job.category_id.Value, Name = job.job_categories.name })
                .Select(group => new HomeCategoryItemViewModel
                {
                    Id = group.Key.Id,
                    Name = group.Key.Name,
                    JobCount = group.Count()
                })
                .OrderByDescending(category => category.JobCount)
                .ThenBy(category => category.Name)
                .Take(6)
                .ToList();

            var featuredCompaniesRaw = _db.companies
                .AsNoTracking()
                .Where(company => company.is_verified
                    && company.jobs.Any(job => job.status == JobStatus.Published && !job.closed_by_admin
                        && (job.reject_reason == null || job.reject_reason == string.Empty)))
                .Select(company => new
                {
                    Id = company.id,
                    Name = company.name,
                    LogoUrl = company.logo_url,
                    Description = company.description,
                    JobCount = company.jobs.Count(job => job.status == JobStatus.Published && !job.closed_by_admin
                        && (job.reject_reason == null || job.reject_reason == string.Empty))
                })
                .OrderByDescending(company => company.JobCount)
                .ThenBy(company => company.Name)
                .Take(6)
                .ToList();

            var featuredCompanies = featuredCompaniesRaw
                .Select(company => new FeaturedCompanyItemViewModel
                {
                    Id = company.Id,
                    Name = company.Name,
                    LogoUrl = company.LogoUrl,
                    JobCount = company.JobCount,
                    Description = CleanDescription(company.Description, 120)
                })
                .ToList();

            var latestNews = _db.news_articles.AsNoTracking()
                .Where(article => article.status == NewsStatus.Published
                    && article.published_at.HasValue && article.published_at.Value <= now)
                .OrderByDescending(article => article.published_at)
                .ThenByDescending(article => article.id)
                .Take(3)
                .Select(article => new NewsListItemViewModel
                {
                    Id = article.id,
                    Title = article.title,
                    Summary = article.summary,
                    CoverImageUrl = article.cover_image_url,
                    PublishedAt = article.published_at
                }).ToList();

            return new HomeIndexViewModel
            {
                ActiveJobCount = _db.jobs.AsNoTracking().Count(job => job.status == JobStatus.Published
                    && (!job.expires_at.HasValue || job.expires_at.Value >= now)
                    && !job.closed_by_admin && (job.reject_reason == null || job.reject_reason == string.Empty)),
                CompanyCount = _db.companies.AsNoTracking().Count(),
                CandidateCount = _db.candidates.AsNoTracking().Count(),
                LatestJobs = latestJobs,
                TopCategories = topCategories,
                FeaturedCompanies = featuredCompanies,
                LatestNews = latestNews
            };
        }

        private static string CleanDescription(string text, int maxLength = 120)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            var cleaned = text.Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();
            while (cleaned.Contains("  "))
            {
                cleaned = cleaned.Replace("  ", " ");
            }

            if (string.IsNullOrWhiteSpace(cleaned))
                return null;

            if (cleaned.Length > maxLength)
            {
                cleaned = cleaned.Substring(0, maxLength).TrimEnd();
            }

            return cleaned;
        }

        private class HomeJobSkillRow
        {
            public long JobId { get; set; }
            public string Name { get; set; }
        }
    }
}
