using System.Collections.Generic;
using recruitment_website.Models.Notification;

namespace recruitment_website.Services
{
    public interface INotificationService
    {
        void Create(long userId, string type, string title, string body, string linkUrl, long? createdBy);
        void NotifyAdminsOfContact(string senderName, string senderEmail, string message);
        void Broadcast(string targetRole, string title, string body, string linkUrl, long adminId);
        int UnreadCount(long userId, string role);
        IList<NotificationItemViewModel> GetLatest(long userId, string role, int take);
        NotificationPageResult GetPage(long userId, string role, int page, int pageSize);
        bool MarkRead(long userId, string role, long id);
        void MarkAllRead(long userId, string role);
        NotificationPageResult GetAdminBroadcasts(long adminId, int page, int pageSize);
    }
}
