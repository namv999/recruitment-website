using recruitment_website.Models.Application;

namespace recruitment_website.Services
{
    public interface IMatchingService
    {
        MatchResult Calculate(long jobId, long candidateId);
    }
}
