using System;
using Newtonsoft.Json;

namespace recruitment_website.Models.Api
{
    public class JobListItemDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("categoryName")]
        public string CategoryName { get; set; }

        [JsonProperty("city")]
        public string City { get; set; }

        [JsonProperty("level")]
        public string Level { get; set; }

        [JsonProperty("employmentType")]
        public string EmploymentType { get; set; }

        [JsonProperty("workMode")]
        public string WorkMode { get; set; }

        [JsonProperty("salaryMin")]
        public int? SalaryMin { get; set; }

        [JsonProperty("salaryMax")]
        public int? SalaryMax { get; set; }

        [JsonProperty("salaryNegotiable")]
        public bool SalaryNegotiable { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; }

        [JsonProperty("publishedAt")]
        public DateTime? PublishedAt { get; set; }

        [JsonProperty("company")]
        public CompanySummaryDto Company { get; set; }
    }
}
