using System.Collections.Generic;
using recruitment_website.Models.Shared;

namespace recruitment_website.Models.News
{
    public class NewsIndexViewModel
    {
        public int Page { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages { get; set; }
        public IList<NewsListItemViewModel> Items { get; set; } = new List<NewsListItemViewModel>();
        public PaginationViewModel Pagination { get; set; }
    }
}
