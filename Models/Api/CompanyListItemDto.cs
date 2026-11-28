using Newtonsoft.Json;

namespace recruitment_website.Models.Api
{
    public class CompanyListItemDto : CompanySummaryDto
    {
        [JsonProperty("industry")]
        public string Industry { get; set; }

        [JsonProperty("city")]
        public string City { get; set; }

        [JsonProperty("companySize")]
        public string CompanySize { get; set; }

        [JsonProperty("openJobCount")]
        public int OpenJobCount { get; set; }
    }
}
