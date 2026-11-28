using System;
using System.Collections.Generic;

namespace recruitment_website.Models.News
{
    public class NewsDetailViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string Content { get; set; }
        public string CoverImageUrl { get; set; }
        public DateTime PublishedAt { get; set; }
        public IList<NewsListItemViewModel> RelatedNews { get; set; } = new List<NewsListItemViewModel>();
    }
}
