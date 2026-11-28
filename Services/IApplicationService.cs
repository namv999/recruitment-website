using recruitment_website.DAL;

namespace recruitment_website.Services
{
    public enum ApplicationStatusChangeResult
    {
        Success,
        InvalidTransition
    }

    public interface IApplicationService
    {
        ApplicationStatusChangeResult ChangeEmployerStatus(applications application, string newStatus, long? changedBy);

        ApplicationStatusChangeResult Withdraw(applications application, long? changedBy);
    }
}
