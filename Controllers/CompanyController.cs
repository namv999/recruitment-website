using System;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Filters;
using recruitment_website.Models.Company;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    public class CompanyController : BaseController
    {
        private readonly recruitment_dbEntities _db = new recruitment_dbEntities();
        private const int PageSize = 12;

        [AllowAnonymous]
        public ActionResult Index(string q, int page = 1)
        {
            q = (q ?? "").Trim();
            if (q.Length > 100) q = q.Substring(0, 100);
            if (page < 1) page = 1;

            var now = DateTime.Now;
            IQueryable<companies> query = _db.companies;
            if (q.Length > 0) query = query.Where(c => c.name.Contains(q));

            int total = query.Count();
            int totalPages = (int)Math.Ceiling(total / (double)PageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var rows = query
                .OrderByDescending(c => c.is_verified)
                .ThenBy(c => c.name)
                .Skip((page - 1) * PageSize).Take(PageSize)
                .Select(c => new
                {
                    c.id, c.name, c.logo_url, c.industry, c.city, c.company_size, c.is_verified,
                    OpenJobs = c.jobs.Count(j => j.status == JobStatus.Published
                                              && (j.expires_at == null || j.expires_at > now)
                                              && !j.closed_by_admin && (j.reject_reason == null || j.reject_reason == string.Empty))
                })
                .ToList();

            var vm = new CompanyIndexViewModel
            {
                Keyword = q,
                Page = page,
                PageSize = PageSize,
                TotalItems = total,
                Items = rows.Select(r => new CompanyListItemViewModel
                {
                    Id = r.id,
                    Name = r.name,
                    LogoUrl = r.logo_url,
                    Industry = r.industry,
                    City = r.city,
                    CompanySizeText = SizeText(r.company_size),
                    IsVerified = r.is_verified,
                    OpenJobCount = r.OpenJobs
                }).ToList()
            };
            return View(vm);
        }

        [AllowAnonymous]
        public ActionResult Details(long id)
        {
            var c = _db.companies.AsNoTracking().FirstOrDefault(x => x.id == id);
            if (c == null) return HttpNotFound();

            var now = DateTime.Now;
            var jobRows = _db.jobs
                .Where(j => j.company_id == id
                         && j.status == JobStatus.Published
                         && (j.expires_at == null || j.expires_at > now)
                         && !j.closed_by_admin && (j.reject_reason == null || j.reject_reason == string.Empty))
                .OrderByDescending(j => j.published_at)
                .Take(50)
                .Select(j => new
                {
                    j.id, j.title, j.city, j.level, j.employment_type,
                    j.salary_min, j.salary_max, j.salary_negotiable, j.currency, j.published_at
                })
                .ToList();

            bool canEdit = false;
            if (CurrentUserId.HasValue && CurrentUserRole == UserRole.Employer)
            {
                long userId = CurrentUserId.Value;
                string role = _db.company_members
                    .Where(m => m.company_id == id && m.user_id == userId)
                    .Select(m => m.member_role)
                    .FirstOrDefault();
                canEdit = CompanyMemberRole.CanEditCompany(role);
            }

            var vm = new CompanyDetailViewModel
            {
                Id = c.id,
                Name = c.name,
                LogoUrl = c.logo_url,
                Website = c.website,
                Industry = c.industry,
                CompanySizeText = SizeText(c.company_size),
                Address = c.address,
                City = c.city,
                Contact = GetPublicContact(id),
                Description = c.description,
                IsVerified = c.is_verified,
                CanEdit = canEdit,
                Jobs = jobRows.Select(j => new CompanyJobItemViewModel
                {
                    Id = j.id,
                    Title = j.title,
                    City = j.city,
                    LevelLabel = JobLevel.Label(j.level),
                    EmploymentTypeLabel = EmploymentType.Label(j.employment_type),
                    SalaryMin = j.salary_min,
                    SalaryMax = j.salary_max,
                    SalaryNegotiable = j.salary_negotiable,
                    Currency = (j.currency ?? "").Trim(),
                    PublishedAt = j.published_at
                }).ToList()
            };
            return View(vm);
        }

        [AuthorizeRole(UserRole.Employer)]
        public new ActionResult Profile()
        {
            var membership = GetMembership();
            if (membership == null) return NoCompany();

            var company = membership.companies;
            SetCurrentUserAvatarUrl(company.logo_url);
            return View(new CompanyProfileViewModel
            {
                Id = company.id,
                Name = company.name,
                TaxCode = company.tax_code,
                LogoUrl = company.logo_url,
                Website = company.website,
                Industry = company.industry,
                CompanySizeText = SizeText(company.company_size),
                Address = company.address,
                City = company.city,
                Description = company.description,
                IsVerified = company.is_verified,
                MemberRoleLabel = CompanyMemberRole.Label(membership.member_role),
                CanEdit = CompanyMemberRole.CanEditCompany(membership.member_role)
            });
        }

        [HttpGet]
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult Edit()
        {
            var membership = GetMembership();
            if (membership == null) return NoCompany();
            if (!CompanyMemberRole.CanEditCompany(membership.member_role)) return NoEditPermission();

            var company = membership.companies;
            var vm = new CompanyEditViewModel
            {
                Name = company.name,
                TaxCode = company.tax_code,
                Website = company.website,
                Industry = company.industry,
                CompanySize = company.company_size,
                City = company.city,
                Address = company.address,
                Description = company.description,
                MemberFullName = membership.full_name,
                MemberPosition = membership.position,
                MemberPhone = membership.phone
            };
            FillReadOnlyParts(vm, company);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole(UserRole.Employer)]
        public ActionResult Edit(CompanyEditViewModel model, HttpPostedFileBase logoFile)
        {
            var membership = GetMembership();
            if (membership == null) return NoCompany();
            if (!CompanyMemberRole.CanEditCompany(membership.member_role)) return NoEditPermission();

            var company = membership.companies;
            bool taxLocked = !string.IsNullOrEmpty(company.tax_code);
            string newTax = NullIfEmpty(model.TaxCode);
            if (!taxLocked && newTax != null && _db.companies.Any(x => x.tax_code == newTax && x.id != company.id))
                ModelState.AddModelError("TaxCode", "Mã số thuế đã tồn tại trong hệ thống.");

            if (!string.IsNullOrEmpty(model.CompanySize) && !CompanySizeRange.IsValid(model.CompanySize))
                ModelState.AddModelError("CompanySize", "Quy mô công ty không hợp lệ.");

            string website = NullIfEmpty(model.Website);
            if (website != null && !IsValidWebsite(website))
                ModelState.AddModelError("Website", "Website phải bắt đầu bằng http:// hoặc https://");

            string logoError = CompanyLogoStorage.Validate(logoFile);
            if (logoError != null) ModelState.AddModelError("logoFile", logoError);

            if (!ModelState.IsValid)
            {
                FillReadOnlyParts(model, company);
                return View(model);
            }

            string oldLogo = company.logo_url;
            string newLogo = null;
            if (logoFile != null && logoFile.ContentLength > 0)
                newLogo = CompanyLogoStorage.Save(logoFile, Server);

            company.name = model.Name.Trim();
            if (!taxLocked) company.tax_code = newTax;
            company.website = website;
            company.industry = NullIfEmpty(model.Industry);
            company.company_size = NullIfEmpty(model.CompanySize);
            company.city = NullIfEmpty(model.City);
            company.address = NullIfEmpty(model.Address);
            company.description = NullIfEmpty(model.Description);
            membership.full_name = (model.MemberFullName ?? "").Trim();
            membership.position = NullIfEmpty(model.MemberPosition);
            membership.phone = NullIfEmpty(model.MemberPhone);
            if (newLogo != null) company.logo_url = newLogo;
            else if (model.RemoveLogo) company.logo_url = null;
            company.updated_at = DateTime.Now;

            try
            {
                _db.SaveChanges();
            }
            catch
            {
                if (newLogo != null) CompanyLogoStorage.DeleteOwned(newLogo, Server);
                throw;
            }

            if (company.logo_url != oldLogo) CompanyLogoStorage.DeleteOwned(oldLogo, Server);
            SetCurrentUserAvatarUrl(company.logo_url);

            TempData["Success"] = "Đã cập nhật hồ sơ công ty.";
            return RedirectToAction("Profile");
        }

        private company_members GetMembership()
        {
            long userId = CurrentUserId.GetValueOrDefault();
            return _db.company_members
                .Include(x => x.companies)
                .Where(x => x.user_id == userId)
                .OrderBy(x => x.company_id)
                .FirstOrDefault();
        }

        private CompanyContactViewModel GetPublicContact(long companyId)
        {
            return _db.company_members.AsNoTracking()
                .Where(m => m.company_id == companyId
                    && (m.member_role == CompanyMemberRole.Owner || m.member_role == CompanyMemberRole.Recruiter))
                .OrderBy(m => string.IsNullOrEmpty(m.phone) ? 1 : 0)
                .ThenBy(m => string.IsNullOrEmpty(m.position) ? 1 : 0)
                .ThenBy(m => m.member_role == CompanyMemberRole.Owner ? 0 : 1)
                .ThenBy(m => m.user_id)
                .Select(m => new CompanyContactViewModel
                {
                    FullName = m.full_name,
                    Position = m.position,
                    Phone = m.phone
                })
                .FirstOrDefault();
        }

        private static void FillReadOnlyParts(CompanyEditViewModel vm, companies company)
        {
            vm.CurrentLogoUrl = company.logo_url;
            vm.TaxCodeLocked = !string.IsNullOrEmpty(company.tax_code);
            if (vm.TaxCodeLocked) vm.TaxCode = company.tax_code;
        }

        private ActionResult NoCompany()
        {
            TempData["Error"] = "Tài khoản chưa gắn với công ty nào. Vui lòng liên hệ quản trị viên.";
            return RedirectToAction("Index", "Home");
        }

        private ActionResult NoEditPermission()
        {
            TempData["Error"] = "Bạn chỉ có quyền xem thông tin công ty.";
            return RedirectToAction("Profile");
        }

        private static bool IsValidWebsite(string url)
        {
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static string SizeText(string size)
        {
            return string.IsNullOrEmpty(size) ? null : size + " nhân viên";
        }

        private static string NullIfEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
