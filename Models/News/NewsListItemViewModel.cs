using System;

namespace recruitment_website.Models.News
{
    public class NewsListItemViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string CoverImageUrl { get; set; }
        public DateTime? PublishedAt { get; set; }
    }
}
