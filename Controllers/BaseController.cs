using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using recruitment_website.Constants;
using recruitment_website.DAL;

namespace recruitment_website.Controllers
{
    /* 
        Controller nền tảng dùng chung: quản lý trạng thái đăng nhập, 
            lấy UserId/Role từ Session, 
            chặn user chưa đăng nhập và cung cấp thông tin đăng nhập cho View.
    */
    public class BaseController : Controller
    {
        private const string ActiveUserCheckItemKey = "__RecruitmentActiveUserChecked";
        private const string AvatarUrlLoadedSessionKey = "__RecruitmentAvatarUrlLoaded";

        /// <summary>
        /// Checks the signed-in user's current database status once per request. Shared by this
        /// base controller and AuthorizeRoleAttribute so a locked session cannot pass either path.
        /// </summary>
        internal static bool EnsureActiveUserSession(ActionExecutingContext filterContext)
        {
            var items = filterContext.HttpContext.Items;
            if (items.Contains(ActiveUserCheckItemKey))
                return (bool)items[ActiveUserCheckItemKey];

            var session = filterContext.HttpContext.Session;
            var userId = session["UserId"] as long?;
            if (!userId.HasValue)
            {
                items[ActiveUserCheckItemKey] = true;
                return true;
            }

            string status;
            using (var db = new recruitment_dbEntities())
            {
                status = db.users.AsNoTracking()
                    .Where(user => user.id == userId.Value)
                    .Select(user => user.status)
                    .FirstOrDefault();
            }

            bool isActive = status == UserStatus.Active;
            if (isActive)
            {
                items[ActiveUserCheckItemKey] = true;
                return true;
            }

            session.Clear();
            filterContext.Controller.TempData["Error"] = "Tài khoản đã bị khóa";

            bool isLoginAction =
                string.Equals(filterContext.ActionDescriptor.ControllerDescriptor.ControllerName, "Account", StringComparison.OrdinalIgnoreCase)
                && string.Equals(filterContext.ActionDescriptor.ActionName, "Login", StringComparison.OrdinalIgnoreCase);
            if (isLoginAction)
            {
                items[ActiveUserCheckItemKey] = true;
                return true;
            }

            items[ActiveUserCheckItemKey] = false;
            filterContext.Result = new RedirectResult("~/Account/Login");
            return false;
        }

        protected long? CurrentUserId
        {
            get { return Session["UserId"] as long?; }
        }

        protected string CurrentUserRole
        {
            get { return Session["UserRole"] as string; } // "admin" | "employer" | "candidate"
        }

        protected bool IsLoggedIn
        {
            get { return CurrentUserId.HasValue; }
        }

        protected void SetCurrentUserAvatarUrl(string avatarUrl)
        {
            Session["AvatarUrl"] = avatarUrl;
            Session[AvatarUrlLoadedSessionKey] = true;
        }

        private void EnsureCurrentUserAvatarUrl()
        {
            if (!IsLoggedIn || (Session[AvatarUrlLoadedSessionKey] as bool?) == true) return;

            long userId = CurrentUserId.Value;
            string avatarUrl = null;
            using (var db = new recruitment_dbEntities())
            {
                if (CurrentUserRole == UserRole.Candidate)
                {
                    avatarUrl = db.candidates.AsNoTracking()
                        .Where(candidate => candidate.user_id == userId)
                        .Select(candidate => candidate.avatar_url)
                        .FirstOrDefault();
                }
                else if (CurrentUserRole == UserRole.Employer)
                {
                    avatarUrl = db.company_members.AsNoTracking()
                        .Where(member => member.user_id == userId)
                        .OrderBy(member => member.company_id)
                        .Select(member => member.companies.logo_url)
                        .FirstOrDefault();
                }
            }

            SetCurrentUserAvatarUrl(avatarUrl);
        }

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!EnsureActiveUserSession(filterContext)) return;

            bool allowAnonymous =
                filterContext.ActionDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true) ||
                filterContext.ActionDescriptor.ControllerDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true);

            if (!allowAnonymous && !IsLoggedIn)
            {
                filterContext.Result = RedirectToAction("Login", "Account");
                return;
            }

            EnsureCurrentUserAvatarUrl();

            // Đẩy 2 biến này lên mọi View kế thừa BaseController — dùng cho _Layout
            ViewBag.IsLoggedIn = IsLoggedIn;
            ViewBag.CurrentUserRole = CurrentUserRole;

            base.OnActionExecuting(filterContext);
        }
    }
}
