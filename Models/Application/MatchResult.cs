using System.Collections.Generic;

namespace recruitment_website.Models.Application
{
    public class MatchResult
    {
        public decimal? Score { get; set; }
        public int? RequiredMatched { get; set; }
        public int? RequiredTotal { get; set; }
        public bool HasCriteria { get; set; }
        public List<string> MissingRequiredSkillNames { get; set; } = new List<string>();
    }
}
