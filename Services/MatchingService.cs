using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.Application;

namespace recruitment_website.Services
{
    public class MatchingService : IMatchingService
    {
        private readonly recruitment_dbEntities _db;

        public MatchingService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public MatchResult Calculate(long jobId, long candidateId)
        {
            // Score = 100 × đáp ứng weight / tổng weight; required được đếm riêng theo cùng tiêu chí proficiency và years.
            var jobSkills = _db.job_skills.AsNoTracking()
                .Where(skill => skill.job_id == jobId)
                .Select(skill => new
                {
                    skill.skill_id,
                    skill.importance,
                    skill.weight,
                    skill.min_proficiency,
                    skill.min_years,
                    SkillName = skill.skills.name
                })
                .ToList();

            if (jobSkills.Count == 0)
                return new MatchResult { HasCriteria = false };

            var skillIds = jobSkills.Select(skill => skill.skill_id).ToList();
            var candidateSkills = _db.candidate_skills.AsNoTracking()
                .Where(skill => skill.candidate_id == candidateId && skillIds.Contains(skill.skill_id))
                .Select(skill => new
                {
                    skill.skill_id,
                    skill.proficiency,
                    skill.years_experience
                })
                .ToList()
                .ToDictionary(skill => skill.skill_id);

            decimal totalWeight = 0m;
            decimal matchedWeight = 0m;
            int requiredTotal = 0;
            int requiredMatched = 0;
            var missingRequiredSkills = new List<string>();

            foreach (var jobSkill in jobSkills)
            {
                totalWeight += jobSkill.weight;
                var candidateSkill = candidateSkills.ContainsKey(jobSkill.skill_id)
                    ? candidateSkills[jobSkill.skill_id]
                    : null;
                var isMatched = candidateSkill != null
                    && candidateSkill.proficiency >= jobSkill.min_proficiency
                    && candidateSkill.years_experience >= jobSkill.min_years;

                if (isMatched)
                    matchedWeight += jobSkill.weight;

                if (jobSkill.importance == SkillImportance.Required)
                {
                    requiredTotal++;
                    if (isMatched)
                        requiredMatched++;
                    else
                        missingRequiredSkills.Add(jobSkill.SkillName);
                }
            }

            return new MatchResult
            {
                HasCriteria = true,
                Score = totalWeight == 0m ? 0m : decimal.Round(100m * matchedWeight / totalWeight, 2),
                RequiredMatched = requiredMatched,
                RequiredTotal = requiredTotal,
                MissingRequiredSkillNames = missingRequiredSkills
            };
        }
    }
}
