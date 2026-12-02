using recruitment_website.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.Models;
using recruitment_website.Models.Auth;
using recruitment_website.Services;

namespace recruitment_website.Controllers
{
    public class AccountController : BaseController
    {
        private readonly recruitment_dbEntities db = new recruitment_dbEntities();

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = db.users.FirstOrDefault(u => u.email == model.Email && u.status == UserStatus.Active);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.password_hash))
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            Session["UserId"] = user.id;
            Session["UserRole"] = user.role;
            Session["FullName"] = GetFullName(user);
            SetCurrentUserAvatarUrl(GetAvatarUrl(user));

            user.last_login_at = DateTime.Now;
            db.SaveChanges();

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [ActionName("Logout")]
        public ActionResult LogoutGet()
        {
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        private string GetFullName(users user)
        {
            if (user.role == UserRole.Candidate)
                return user.candidates.FirstOrDefault()?.full_name ?? user.email;
            return user.company_members.OrderBy(member => member.company_id).FirstOrDefault()?.full_name ?? user.email;
        }

        private string GetAvatarUrl(users user)
        {
            if (user.role == UserRole.Candidate)
                return db.candidates
                    .Where(candidate => candidate.user_id == user.id)
                    .Select(candidate => candidate.avatar_url)
                    .FirstOrDefault();
            if (user.role == UserRole.Employer)
                return db.company_members
                    .Where(member => member.user_id == user.id)
                    .OrderBy(member => member.company_id)
                    .Select(member => member.companies.logo_url)
                    .FirstOrDefault();
            return null;
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Role chỉ được chọn từ các loại tài khoản công khai; không tin giá trị do client gửi.
            if (model.Role != UserRole.Candidate && model.Role != UserRole.Employer)
            {
                ModelState.AddModelError("Role", "Vai trò tài khoản không hợp lệ.");
                return View(model);
            }

            if (db.users.Any(u => u.email == model.Email))
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                return View(model);
            }

            if (model.Role == UserRole.Candidate && string.IsNullOrWhiteSpace(model.FullName))
            {
                ModelState.AddModelError("FullName", "Vui lòng nhập họ tên.");
                return View(model);
            }
            if (model.Role == UserRole.Employer)
            {
                if (string.IsNullOrWhiteSpace(model.CompanyName))
                {
                    ModelState.AddModelError("CompanyName", "Vui lòng nhập tên công ty.");
                    return View(model);
                }
                if (!string.IsNullOrWhiteSpace(model.TaxCode) && db.companies.Any(c => c.tax_code == model.TaxCode))
                {
                    ModelState.AddModelError("TaxCode", "Mã số thuế đã tồn tại trong hệ thống.");
                    return View(model);
                }
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var newUser = new users
                    {
                        email = model.Email,
                        password_hash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                        role = model.Role,
                        status = UserStatus.Active,
                        created_at = DateTime.Now,
                        updated_at = DateTime.Now
                    };
                    db.users.Add(newUser);
                    db.SaveChanges();

                    if (model.Role == UserRole.Candidate)
                    {
                        db.candidates.Add(new candidates
                        {
                            user_id = newUser.id,
                            full_name = model.FullName,
                            open_to_work = true,
                            total_experience_years = 0,
                            created_at = DateTime.Now,
                            updated_at = DateTime.Now
                        });
                    }
                    else // employer
                    {
                        var newCompany = new companies
                        {
                            name = model.CompanyName,
                            tax_code = string.IsNullOrWhiteSpace(model.TaxCode) ? null : model.TaxCode,
                            is_verified = false,
                            created_at = DateTime.Now,
                            updated_at = DateTime.Now
                        };
                        db.companies.Add(newCompany);
                        db.SaveChanges();

                        db.company_members.Add(new company_members
                        {
                            company_id = newCompany.id,
                            user_id = newUser.id,
                            full_name = model.FullName ?? model.Email,
                            member_role = CompanyMemberRole.Owner
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Có lỗi xảy ra, vui lòng thử lại.");
                    return View(model);
                }
            }

            TempData["Success"] = "Vui lòng đăng nhập lại để tiếp tục.";
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            if (IsLoggedIn) return RedirectToAction("Index", "Home");
            return View(new ForgotPasswordViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            IPasswordResetService service = new PasswordResetService(db, new SmtpEmailService());
            service.RequestOtp(model.Email);

            TempData["Success"] = "Nếu email tồn tại trong hệ thống, mã OTP 6 số đã được gửi. Mã có hiệu lực 10 phút.";
            return RedirectToAction("ResetPassword", new { email = model.Email });
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult ResetPassword(string email)
        {
            if (IsLoggedIn) return RedirectToAction("Index", "Home");
            return View(new ResetPasswordViewModel { Email = email });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            IPasswordResetService service = new PasswordResetService(db, new SmtpEmailService());
            if (!service.ResetPassword(model.Email, model.Otp, model.NewPassword))
            {
                ModelState.AddModelError(string.Empty, "Mã OTP không đúng hoặc đã hết hạn.");
                return View(model);
            }

            TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập bằng mật khẩu mới.";
            return RedirectToAction("Login");
        }
    }
}
