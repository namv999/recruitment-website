using System;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;

namespace recruitment_website.Services
{
    public enum AdminJobActionResult
    {
        Success,
        NotFound,
        InvalidState,
        InvalidReason,
        Expired
    }

    public class AdminJobService
    {
        private readonly recruitment_dbEntities _db;

        public AdminJobService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public AdminJobActionResult RejectJob(long jobId, string reason)
        {
            var job = _db.jobs.Find(jobId);
            if (job == null) return AdminJobActionResult.NotFound;
            if (job.status != JobStatus.Pending) return AdminJobActionResult.InvalidState;

            reason = (reason ?? string.Empty).Trim();
            if (reason.Length < 10 || reason.Length > 500)
                return AdminJobActionResult.InvalidReason;

            DateTime now = DateTime.Now;
            job.status = JobStatus.Draft;
            job.reject_reason = reason;
            job.rejected_at = now;
            job.updated_at = now;
            _db.SaveChanges();
            return AdminJobActionResult.Success;
        }

        public AdminJobActionResult CloseJob(long jobId, string reason)
        {
            var job = _db.jobs.Find(jobId);
            if (job == null) return AdminJobActionResult.NotFound;
            if (job.status != JobStatus.Published && job.status != JobStatus.Paused)
                return AdminJobActionResult.InvalidState;

            reason = (reason ?? string.Empty).Trim();
            if (reason.Length < 10 || reason.Length > 500)
                return AdminJobActionResult.InvalidReason;

            job.status = JobStatus.Closed;
            job.closed_by_admin = true;
            job.updated_at = DateTime.Now;
            _db.SaveChanges();
            return AdminJobActionResult.Success;
        }

        public AdminJobActionResult ReopenJob(long jobId)
        {
            var job = _db.jobs.Find(jobId);
            if (job == null) return AdminJobActionResult.NotFound;
            if (job.status != JobStatus.Closed || !job.closed_by_admin)
                return AdminJobActionResult.InvalidState;

            DateTime now = DateTime.Now;
            if (job.expires_at.HasValue && job.expires_at.Value < now)
                return AdminJobActionResult.Expired;

            job.status = JobStatus.Published;
            job.closed_by_admin = false;
            job.updated_at = now;
            _db.SaveChanges();
            return AdminJobActionResult.Success;
        }
    }
}
