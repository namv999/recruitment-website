using System.Collections.Generic;

namespace recruitment_website.Models.Company
{
    public class CompanyDetailViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string LogoUrl { get; set; }
        public string Website { get; set; }
        public string Industry { get; set; }
        public string CompanySizeText { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public CompanyContactViewModel Contact { get; set; }
        public string WebsiteUrl { get { return CompanyContactViewModel.SafeWebsiteUrl(Website); } }
        public string Description { get; set; }
        public bool IsVerified { get; set; }
        public bool CanEdit { get; set; }
        public List<CompanyJobItemViewModel> Jobs { get; set; } = new List<CompanyJobItemViewModel>();
    }
}
