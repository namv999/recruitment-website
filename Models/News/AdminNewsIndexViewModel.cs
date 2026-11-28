using System;
using System.Collections.Generic;
using recruitment_website.Constants;

namespace recruitment_website.Models.News
{
    public class AdminNewsIndexViewModel
    {
        public string Status { get; set; }
        public string Keyword { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public IList<AdminNewsListItemViewModel> Items { get; set; } = new List<AdminNewsListItemViewModel>();
        public string[] Statuses { get { return NewsStatus.All; } }
    }

    public class AdminNewsListItemViewModel : NewsListItemViewModel
    {
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
