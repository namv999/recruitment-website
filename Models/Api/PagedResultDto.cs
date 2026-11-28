using System.Collections.Generic;
using Newtonsoft.Json;

namespace recruitment_website.Models.Api
{
    public class PagedResultDto<T>
    {
        [JsonProperty("page")]
        public int Page { get; set; }

        [JsonProperty("pageSize")]
        public int PageSize { get; set; }

        [JsonProperty("total")]
        public int Total { get; set; }

        [JsonProperty("items")]
        public List<T> Items { get; set; } = new List<T>();
    }
}
