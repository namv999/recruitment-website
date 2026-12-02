using System;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Api;

namespace recruitment_website.Services
{
    /// <summary>Read-only, session-independent queries used by the public Web API.</summary>
    public class PublicApiService
    {
        private readonly recruitment_dbEntities _db;
        private readonly JobService _jobService;

        public PublicApiService(recruitment_dbEntities db)
        {
            _db = db;
            _jobService = new JobService(db);
        }

        public PagedResultDto<JobListItemDto> GetJobs(
            string keyword, int? categoryId, string city, string level,
            string employmentType, string workMode, int? salaryMin,
            int page, int pageSize)
        {
            DateTime now = DateTime.Now;
            var query = _jobService.PublicJobsQuery(now);

            keyword = Normalize(keyword, 100);
            city = Normalize(city, 100);
            if (!string.IsNullOrEmpty(keyword)) query = query.Where(j => j.title.Contains(keyword));
            if (categoryId.HasValue) query = query.Where(j => j.category_id == categoryId.Value && j.job_categories.is_active);
            if (!string.IsNullOrEmpty(city)) query = query.Where(j => j.city == city);
            if (JobLevel.All.Contains(level)) query = query.Where(j => j.level == level);
            if (EmploymentType.All.Contains(employmentType)) query = query.Where(j => j.employment_type == employmentType);
            if (WorkMode.All.Contains(workMode)) query = query.Where(j => j.work_mode == workMode);
            if (salaryMin.HasValue && salaryMin.Value >= 0)
            {
                int minimum = salaryMin.Value;
                query = query.Where(j => (j.salary_max ?? j.salary_min) >= minimum);
            }

            int total = query.Count();
            page = Math.Max(page, 1);
            pageSize = NormalizePageSize(pageSize);
            page = ClampPage(page, pageSize, total);
            var items = query.OrderByDescending(j => j.published_at).ThenByDescending(j => j.id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(j => new JobListItemDto
                {
                    Id = j.id,
                    Title = j.title,
                    CategoryName = j.job_categories == null ? null : j.job_categories.name,
                    City = j.city,
                    Level = j.level,
                    EmploymentType = j.employment_type,
                    WorkMode = j.work_mode,
                    SalaryMin = j.salary_min,
                    SalaryMax = j.salary_max,
                    SalaryNegotiable = j.salary_negotiable,
                    Currency = j.currency,
                    PublishedAt = j.published_at,
                    Company = new CompanySummaryDto
                    {
                        Id = j.companies.id,
                        Name = j.companies.name,
                        LogoUrl = j.companies.logo_url,
                        Website = j.companies.website
                    }
                }).ToList();

            return new PagedResultDto<JobListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = items
            };
        }

        public JobDetailDto GetJob(long id)
        {
            DateTime now = DateTime.Now;
            var job = _jobService.PublicJobsQuery(now).Where(j => j.id == id)
                .Select(j => new JobDetailDto
                {
                    Id = j.id,
                    Title = j.title,
                    CategoryName = j.job_categories == null ? null : j.job_categories.name,
                    City = j.city,
                    Level = j.level,
                    EmploymentType = j.employment_type,
                    WorkMode = j.work_mode,
                    SalaryMin = j.salary_min,
                    SalaryMax = j.salary_max,
                    SalaryNegotiable = j.salary_negotiable,
                    Currency = j.currency,
                    PublishedAt = j.published_at,
                    Description = j.description,
                    Requirements = j.requirements,
                    Benefits = j.benefits,
                    Address = j.address,
                    MinExperienceYears = j.min_experience_years,
                    MinEducation = j.min_education,
                    Headcount = j.headcount,
                    ExpiresAt = j.expires_at,
                    Company = new CompanySummaryDto
                    {
                        Id = j.companies.id,
                        Name = j.companies.name,
                        LogoUrl = j.companies.logo_url,
                        Website = j.companies.website
                    }
                }).FirstOrDefault();

            if (job == null) return null;

            job.Skills = _db.job_skills.AsNoTracking().Where(skill => skill.job_id == id)
                .OrderByDescending(skill => skill.weight)
                .ThenBy(skill => skill.skills.name)
                .Select(skill => new JobSkillDto
                {
                    Name = skill.skills.name,
                    Importance = skill.importance,
                    Weight = skill.weight,
                    MinProficiency = skill.min_proficiency,
                    MinYears = skill.min_years
                }).ToList();

            return job;
        }

        public PagedResultDto<CompanyListItemDto> GetCompanies(string keyword, int page, int pageSize)
        {
            DateTime now = DateTime.Now;
            keyword = Normalize(keyword, 100);
            IQueryable<companies> query = _db.companies.AsNoTracking();
            if (!string.IsNullOrEmpty(keyword)) query = query.Where(company => company.name.Contains(keyword));

            int total = query.Count();
            page = Math.Max(page, 1);
            pageSize = NormalizePageSize(pageSize);
            page = ClampPage(page, pageSize, total);
            var items = query.OrderByDescending(company => company.is_verified)
                .ThenBy(company => company.name).ThenBy(company => company.id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(company => new CompanyListItemDto
                {
                    Id = company.id,
                    Name = company.name,
                    LogoUrl = company.logo_url,
                    Website = company.website,
                    Industry = company.industry,
                    City = company.city,
                    CompanySize = company.company_size,
                    OpenJobCount = _jobService.PublicJobsQuery(now).Count(job => job.company_id == company.id)
                }).ToList();

            return new PagedResultDto<CompanyListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = items
            };
        }

        public CompanyDetailDto GetCompany(long id)
        {
            DateTime now = DateTime.Now;
            var company = _db.companies.AsNoTracking().Where(item => item.id == id)
                .Select(item => new CompanyDetailDto
                {
                    Id = item.id,
                    Name = item.name,
                    LogoUrl = item.logo_url,
                    Website = item.website,
                    Industry = item.industry,
                    City = item.city,
                    CompanySize = item.company_size,
                    Address = item.address,
                    Description = item.description,
                    OpenJobCount = _jobService.PublicJobsQuery(now).Count(job => job.company_id == item.id)
                }).FirstOrDefault();

            if (company == null) return null;

            company.Jobs = _jobService.PublicJobsQuery(now).Where(job => job.company_id == id)
                .OrderByDescending(job => job.published_at).ThenByDescending(job => job.id)
                .Take(20)
                .Select(job => new JobListItemDto
                {
                    Id = job.id,
                    Title = job.title,
                    CategoryName = job.job_categories == null ? null : job.job_categories.name,
                    City = job.city,
                    Level = job.level,
                    EmploymentType = job.employment_type,
                    WorkMode = job.work_mode,
                    SalaryMin = job.salary_min,
                    SalaryMax = job.salary_max,
                    SalaryNegotiable = job.salary_negotiable,
                    Currency = job.currency,
                    PublishedAt = job.published_at,
                    Company = new CompanySummaryDto
                    {
                        Id = job.companies.id,
                        Name = job.companies.name,
                        LogoUrl = job.companies.logo_url,
                        Website = job.companies.website
                    }
                }).ToList();

            return company;
        }

        public static int NormalizePageSize(int pageSize)
        {
            if (pageSize < 1) return 10;
            return Math.Min(pageSize, 50);
        }

        private static int ClampPage(int page, int pageSize, int total)
        {
            int lastPage = (int)Math.Ceiling(total / (double)pageSize);
            return lastPage == 0 ? 1 : Math.Min(page, lastPage);
        }

        private static string Normalize(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = value.Trim();
            return value.Length > maxLength ? value.Substring(0, maxLength) : value;
        }
    }
}
