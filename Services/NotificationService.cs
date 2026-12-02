using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Notification;

namespace recruitment_website.Services
{
    public class NotificationService : INotificationService
    {
        private readonly recruitment_dbEntities _db;

        public NotificationService() : this(new recruitment_dbEntities()) { }
        public NotificationService(recruitment_dbEntities db) { _db = db; }

        public void Create(long userId, string type, string title, string body, string linkUrl, long? createdBy)
        {
            Validate(type, title, body, linkUrl);
            _db.notifications.Add(new notifications
            {
                user_id = userId, type = type, title = title.Trim(), body = body.Trim(),
                link_url = linkUrl, created_by = createdBy, is_read = false, created_at = DateTime.Now
            });
            _db.SaveChanges();
        }

        public void NotifyAdminsOfContact(string senderName, string senderEmail, string message)
        {
            senderName = NormalizeContactValue(senderName);
            senderEmail = NormalizeContactValue(senderEmail);
            message = NormalizeContactValue(message);

            string title = "Phản hồi liên hệ từ " + senderName;
            string body = "Email: " + senderEmail + Environment.NewLine + Environment.NewLine + message;
            const string linkUrl = "/Notification/Index";
            Validate(NotificationType.System, title, body, linkUrl);

            _db.notifications.Add(new notifications
            {
                user_id = null,
                target_role = UserRole.Admin,
                type = NotificationType.System,
                title = title,
                body = body,
                link_url = linkUrl,
                created_by = null,
                is_read = false,
                created_at = DateTime.Now
            });
            _db.SaveChanges();
        }

        public void Broadcast(string targetRole, string title, string body, string linkUrl, long adminId)
        {
            if (targetRole != null && targetRole != UserRole.Candidate && targetRole != UserRole.Employer)
                throw new ArgumentException("Vai trò nhận thông báo không hợp lệ.", "targetRole");
            Validate(NotificationType.System, title, body, linkUrl);
            _db.notifications.Add(new notifications
            {
                user_id = null, target_role = targetRole, type = NotificationType.System,
                title = title.Trim(), body = body.Trim(), link_url = linkUrl,
                created_by = adminId, is_read = false, created_at = DateTime.Now
            });
            _db.SaveChanges();
        }

        public int UnreadCount(long userId, string role)
        {
            return _db.notifications.AsNoTracking().Count(n =>
                n.created_at >= _db.users.Where(u => u.id == userId).Select(u => u.created_at).FirstOrDefault() &&
                ((n.user_id == userId && !n.is_read) ||
                 (n.user_id == null && (n.target_role == null || n.target_role == role) &&
                  !_db.notification_reads.Any(r => r.notification_id == n.id && r.user_id == userId))));
        }

        public IList<NotificationItemViewModel> GetLatest(long userId, string role, int take)
        {
            take = Math.Max(1, Math.Min(take, 20));
            return VisibleQuery(userId, role).OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
                .Take(take).ToList();
        }

        public NotificationPageResult GetPage(long userId, string role, int page, int pageSize)
        {
            page = Math.Max(1, page);
            pageSize = Math.Max(1, Math.Min(pageSize, 20));
            var query = VisibleQuery(userId, role);
            int total = query.Count();
            return new NotificationPageResult
            {
                Page = page, PageSize = pageSize, Total = total,
                Items = query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize).ToList()
            };
        }

        public NotificationPageResult GetAdminBroadcasts(long adminId, int page, int pageSize)
        {
            page = Math.Max(1, page);
            pageSize = Math.Max(1, Math.Min(pageSize, 20));
            var query = _db.notifications.AsNoTracking().Where(n => n.user_id == null && n.created_by == adminId)
                .Select(n => new NotificationItemViewModel
                {
                    Id = n.id, Title = n.title, Body = n.body, LinkUrl = n.link_url,
                    Type = n.type, TargetRole = n.target_role, IsRead = false, CreatedAt = n.created_at
                });
            int total = query.Count();
            return new NotificationPageResult
            {
                Page = page, PageSize = pageSize, Total = total,
                Items = query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize).ToList()
            };
        }

        public bool MarkRead(long userId, string role, long id)
        {
            var notification = _db.notifications.FirstOrDefault(n => n.id == id &&
                n.created_at >= _db.users.Where(u => u.id == userId).Select(u => u.created_at).FirstOrDefault() &&
                (n.user_id == userId || (n.user_id == null && (n.target_role == null || n.target_role == role))));
            if (notification == null) return false;
            if (notification.user_id == userId)
            {
                if (!notification.is_read) { notification.is_read = true; _db.SaveChanges(); }
                return true;
            }
            if (!_db.notification_reads.Any(r => r.notification_id == id && r.user_id == userId))
            {
                _db.notification_reads.Add(new notification_reads
                {
                    notification_id = id, user_id = userId, read_at = DateTime.Now
                });
                _db.SaveChanges();
            }
            return true;
        }

        public void MarkAllRead(long userId, string role)
        {
            var privateUnread = _db.notifications.Where(n => n.user_id == userId && !n.is_read &&
                n.created_at >= _db.users.Where(u => u.id == userId).Select(u => u.created_at).FirstOrDefault()).ToList();
            foreach (var item in privateUnread) item.is_read = true;

            var sharedUnreadIds = _db.notifications.AsNoTracking().Where(n => n.user_id == null &&
                n.created_at >= _db.users.Where(u => u.id == userId).Select(u => u.created_at).FirstOrDefault() &&
                (n.target_role == null || n.target_role == role) &&
                !_db.notification_reads.Any(r => r.notification_id == n.id && r.user_id == userId))
                .Select(n => n.id).ToList();
            foreach (long notificationId in sharedUnreadIds)
                _db.notification_reads.Add(new notification_reads
                {
                    notification_id = notificationId, user_id = userId, read_at = DateTime.Now
                });
            if (privateUnread.Count > 0 || sharedUnreadIds.Count > 0) _db.SaveChanges();
        }

        private IQueryable<NotificationItemViewModel> VisibleQuery(long userId, string role)
        {
            var cutoff = _db.users.Where(u => u.id == userId).Select(u => u.created_at).FirstOrDefault();
            var privateItems = _db.notifications.AsNoTracking().Where(n => n.user_id == userId && n.created_at >= cutoff)
                .Select(n => new NotificationItemViewModel
                {
                    Id = n.id, Title = n.title, Body = n.body, LinkUrl = n.link_url,
                    Type = n.type, TargetRole = n.target_role, IsRead = n.is_read, CreatedAt = n.created_at
                });
            var sharedItems = _db.notifications.AsNoTracking().Where(n => n.user_id == null && n.created_at >= cutoff &&
                    (n.target_role == null || n.target_role == role))
                .Select(n => new NotificationItemViewModel
                {
                    Id = n.id, Title = n.title, Body = n.body, LinkUrl = n.link_url,
                    Type = n.type, TargetRole = n.target_role,
                    IsRead = _db.notification_reads.Any(r => r.notification_id == n.id && r.user_id == userId),
                    CreatedAt = n.created_at
                });
            return privateItems.Concat(sharedItems);
        }

        private static void Validate(string type, string title, string body, string linkUrl)
        {
            if (!NotificationType.All.Contains(type)) throw new ArgumentException("Loại thông báo không hợp lệ.", "type");
            if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200) throw new ArgumentException("Tiêu đề không hợp lệ.", "title");
            if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 1000) throw new ArgumentException("Nội dung không hợp lệ.", "body");
            if (!string.IsNullOrEmpty(linkUrl) && (!linkUrl.StartsWith("/", StringComparison.Ordinal) ||
                linkUrl.StartsWith("//", StringComparison.Ordinal) || linkUrl.StartsWith("/\\", StringComparison.Ordinal)))
                throw new ArgumentException("Liên kết phải là đường dẫn nội bộ.", "linkUrl");
        }

        private static string NormalizeContactValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
