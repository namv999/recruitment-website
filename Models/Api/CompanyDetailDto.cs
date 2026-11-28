using System.Collections.Generic;
using Newtonsoft.Json;

namespace recruitment_website.Models.Api
{
    public class CompanySummaryDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("logoUrl")]
        public string LogoUrl { get; set; }

        [JsonProperty("website")]
        public string Website { get; set; }
    }

    public class CompanyDetailDto : CompanyListItemDto
    {
        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("jobs")]
        public List<JobListItemDto> Jobs { get; set; } = new List<JobListItemDto>();
    }
}
