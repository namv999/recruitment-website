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
            var jobSkills = _db.job_skills.AsNoTracking()
                .Where(skill => skill.job_id == jobId)
                .Select(skill => new
                {
                    skill.job_id,
                    skill.skill_id,
                    skill.importance,
                    skill.weight,
                    skill.min_proficiency,
                    skill.min_years,
                    SkillName = skill.skills.name
                })
                .ToList()
                .Select(skill => new JobSkillData
                {
                    JobId = skill.job_id,
                    SkillId = skill.skill_id,
                    Importance = skill.importance,
                    Weight = skill.weight,
                    MinProficiency = skill.min_proficiency,
                    MinYears = skill.min_years,
                    SkillName = skill.SkillName
                }).ToList();

            if (jobSkills.Count == 0)
                return CalculateResult(jobSkills, new Dictionary<int, CandidateSkillData>());

            var skillIds = jobSkills.Select(skill => skill.SkillId).Distinct().ToList();
            var candidateSkills = _db.candidate_skills.AsNoTracking()
                .Where(skill => skill.candidate_id == candidateId && skillIds.Contains(skill.skill_id))
                .Select(skill => new
                {
                    skill.skill_id,
                    skill.proficiency,
                    skill.years_experience
                })
                .ToList()
                .Select(skill => new CandidateSkillData
                {
                    SkillId = skill.skill_id,
                    Proficiency = skill.proficiency,
                    YearsExperience = skill.years_experience
                })
                .ToDictionary(skill => skill.SkillId);

            return CalculateResult(jobSkills, candidateSkills);
        }

        public IDictionary<long, decimal?> CalculateScores(long candidateId, IReadOnlyCollection<long> jobIds)
        {
            bool candidateHasSkills;
            return CalculateScores(candidateId, jobIds, out candidateHasSkills);
        }

        public IDictionary<long, decimal?> CalculateScores(long candidateId, IReadOnlyCollection<long> jobIds, out bool candidateHasSkills)
        {
            var ids = (jobIds ?? new long[0]).Distinct().ToList();

            // Batch query 1: load criteria for the requested jobs.
            var jobSkills = _db.job_skills.AsNoTracking()
                .Where(skill => ids.Contains(skill.job_id))
                .Select(skill => new
                {
                    skill.job_id,
                    skill.skill_id,
                    skill.importance,
                    skill.weight,
                    skill.min_proficiency,
                    skill.min_years,
                    SkillName = skill.skills.name
                })
                .ToList()
                .Select(skill => new JobSkillData
                {
                    JobId = skill.job_id,
                    SkillId = skill.skill_id,
                    Importance = skill.importance,
                    Weight = skill.weight,
                    MinProficiency = skill.min_proficiency,
                    MinYears = skill.min_years,
                    SkillName = skill.SkillName
                }).ToList();

            // Batch query 2: read this candidate's skills once; also tells the UI when their profile has none.
            var candidateSkillRows = _db.candidate_skills.AsNoTracking()
                .Where(skill => skill.candidate_id == candidateId)
                .Select(skill => new
                {
                    skill.skill_id,
                    skill.proficiency,
                    skill.years_experience
                })
                .ToList()
                .Select(skill => new CandidateSkillData
                {
                    SkillId = skill.skill_id,
                    Proficiency = skill.proficiency,
                    YearsExperience = skill.years_experience
                }).ToList();
            candidateHasSkills = candidateSkillRows.Count > 0;
            var candidateSkills = candidateSkillRows.ToDictionary(skill => skill.SkillId);

            var scores = new Dictionary<long, decimal?>();
            foreach (var group in jobSkills.GroupBy(skill => skill.JobId))
                scores[group.Key] = CalculateResult(group.ToList(), candidateSkills).Score;

            foreach (var jobId in ids)
            {
                if (!scores.ContainsKey(jobId))
                    scores[jobId] = null;
            }

            return scores;
        }

        private static MatchResult CalculateResult(IReadOnlyCollection<JobSkillData> jobSkills, IDictionary<int, CandidateSkillData> candidateSkills)
        {
            if (jobSkills == null || jobSkills.Count == 0)
                return new MatchResult { HasCriteria = false };

            decimal totalWeight = 0m;
            decimal matchedWeight = 0m;
            int requiredTotal = 0;
            int requiredMatched = 0;
            var missingRequiredSkills = new List<string>();

            foreach (var jobSkill in jobSkills)
            {
                totalWeight += jobSkill.Weight;
                CandidateSkillData candidateSkill;
                var isMatched = candidateSkills.TryGetValue(jobSkill.SkillId, out candidateSkill)
                    && candidateSkill.Proficiency >= jobSkill.MinProficiency
                    && candidateSkill.YearsExperience >= jobSkill.MinYears;

                if (isMatched)
                    matchedWeight += jobSkill.Weight;

                if (jobSkill.Importance == SkillImportance.Required)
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

        private sealed class JobSkillData
        {
            public long JobId { get; set; }
            public int SkillId { get; set; }
            public string Importance { get; set; }
            public byte Weight { get; set; }
            public byte MinProficiency { get; set; }
            public decimal MinYears { get; set; }
            public string SkillName { get; set; }
        }

        private sealed class CandidateSkillData
        {
            public int SkillId { get; set; }
            public byte Proficiency { get; set; }
            public decimal YearsExperience { get; set; }
        }
    }
}
