using System;
using System.Collections.Generic;

namespace recruitment_website.Models.Company
{
    public class CompanyIndexViewModel
    {
        public string Keyword { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages { get { return (int)Math.Ceiling(TotalItems / (double)PageSize); } }
        public List<CompanyListItemViewModel> Items { get; set; } = new List<CompanyListItemViewModel>();
    }
}
