using System;

namespace recruitment_website.Models.Company
{
    public class CompanyJobItemViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string City { get; set; }
        public string LevelLabel { get; set; }
        public string EmploymentTypeLabel { get; set; }
        public int? SalaryMin { get; set; }
        public int? SalaryMax { get; set; }
        public bool SalaryNegotiable { get; set; }
        public string Currency { get; set; }
        public DateTime? PublishedAt { get; set; }
    }
}
