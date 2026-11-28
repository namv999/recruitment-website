using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace recruitment_website.Models.Api
{
    public class JobDetailDto : JobListItemDto
    {
        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("requirements")]
        public string Requirements { get; set; }

        [JsonProperty("benefits")]
        public string Benefits { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("minExperienceYears")]
        public decimal MinExperienceYears { get; set; }

        [JsonProperty("minEducation")]
        public string MinEducation { get; set; }

        [JsonProperty("headcount")]
        public short Headcount { get; set; }

        [JsonProperty("expiresAt")]
        public DateTime? ExpiresAt { get; set; }

        [JsonProperty("skills")]
        public List<JobSkillDto> Skills { get; set; } = new List<JobSkillDto>();
    }

    public class JobSkillDto
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("importance")]
        public string Importance { get; set; }

        [JsonProperty("weight")]
        public byte Weight { get; set; }

        [JsonProperty("minProficiency")]
        public byte MinProficiency { get; set; }

        [JsonProperty("minYears")]
        public decimal MinYears { get; set; }
    }
}
