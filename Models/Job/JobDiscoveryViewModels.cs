using System;
using System.Collections.Generic;

namespace recruitment_website.Models.Job
{
    public class JobSuggestionViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Company { get; set; }
        public string City { get; set; }
        public string Salary { get; set; }
        public string Url { get; set; }
    }

    public class JobPreviewViewModel
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Company { get; set; }
        public string City { get; set; }
        public string Salary { get; set; }
        public string Level { get; set; }
        public string EmploymentType { get; set; }
        public string WorkMode { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string Summary { get; set; }
        public List<string> Skills { get; set; } = new List<string>();
        public string CoverUrl { get; set; }
        public string Url { get; set; }
    }

    public class JobCoverViewModel
    {
        public string CoverImageUrl { get; set; }
        public string CompanyLogoUrl { get; set; }
        public string CompanyName { get; set; }
        public string Size { get; set; }
    }
}
