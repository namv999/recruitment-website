using System.Collections.Generic;
using recruitment_website.Models.Application;

namespace recruitment_website.Services
{
    public interface IMatchingService
    {
        MatchResult Calculate(long jobId, long candidateId);

        IDictionary<long, decimal?> CalculateScores(long candidateId, IReadOnlyCollection<long> jobIds);

        IDictionary<long, decimal?> CalculateScores(long candidateId, IReadOnlyCollection<long> jobIds, out bool candidateHasSkills);
    }
}
