using System;
using System.Collections.Generic;

namespace recruitment_website.Models.Notification
{
    public class NotificationItemViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string LinkUrl { get; set; }
        public string Type { get; set; }
        public string TargetRole { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class NotificationPageResult
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
        public List<NotificationItemViewModel> Items { get; set; } = new List<NotificationItemViewModel>();
    }

    public class NotificationIndexViewModel : NotificationPageResult { }

    public class AdminNotificationsViewModel : NotificationPageResult
    {
        public string TargetRole { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
    }

}
