using System;
using recruitment_website.Constants;
using recruitment_website.DAL;

namespace recruitment_website.Services
{
    public class ApplicationService : IApplicationService
    {
        private readonly recruitment_dbEntities _db;

        public ApplicationService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public ApplicationStatusChangeResult ChangeEmployerStatus(applications application, string newStatus, long? changedBy)
        {
            if (!ApplicationStatus.CanEmployerChange(application.status, newStatus))
                return ApplicationStatusChangeResult.InvalidTransition;

            return SaveStatusChange(application, newStatus, changedBy);
        }

        public ApplicationStatusChangeResult Withdraw(applications application, long? changedBy)
        {
            if (!ApplicationStatus.CanWithdraw(application.status))
                return ApplicationStatusChangeResult.InvalidTransition;

            return SaveStatusChange(application, ApplicationStatus.Withdrawn, changedBy);
        }

        private ApplicationStatusChangeResult SaveStatusChange(applications application, string newStatus, long? changedBy)
        {
            string oldStatus = application.status;
            if (oldStatus == newStatus) return ApplicationStatusChangeResult.Success;

            var now = DateTime.Now;
            application.status = newStatus;
            application.updated_at = now;

            _db.application_status_history.Add(new application_status_history
            {
                application_id = application.id,
                from_status = oldStatus,
                to_status = newStatus,
                changed_by = changedBy,
                note = null,
                changed_at = now
            });

            _db.SaveChanges();
            return ApplicationStatusChangeResult.Success;
        }
    }
}
