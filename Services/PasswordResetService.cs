using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using recruitment_website.Constants;
using recruitment_website.DAL;

namespace recruitment_website.Services
{
    public class PasswordResetService : IPasswordResetService
    {
        private readonly recruitment_dbEntities _db;
        private readonly IEmailService _email;

        public PasswordResetService(recruitment_dbEntities db, IEmailService email)
        {
            _db = db;
            _email = email;
        }

        public void RequestOtp(string email)
        {
            email = (email ?? string.Empty).Trim();
            var user = _db.users.FirstOrDefault(u => u.email == email && u.status == UserStatus.Active);
            if (user == null) return;

            var now = DateTime.Now;
            var oneHourAgo = now.AddHours(-1);
            var recent = _db.password_reset_otps
                .Where(o => o.user_id == user.id && o.created_at >= oneHourAgo)
                .OrderByDescending(o => o.created_at)
                .ToList();

            if (recent.Count >= PasswordResetRules.MaxRequestsPerHour) return;
            if (recent.Count > 0 && (now - recent[0].created_at).TotalSeconds < PasswordResetRules.ResendCooldownSeconds) return;

            foreach (var old in _db.password_reset_otps.Where(o => o.user_id == user.id && o.used_at == null))
                old.used_at = now;

            string otp = GenerateOtp();
            _db.password_reset_otps.Add(new password_reset_otps
            {
                user_id = user.id,
                otp_hash = BCrypt.Net.BCrypt.HashPassword(otp),
                expires_at = now.AddMinutes(PasswordResetRules.OtpLifetimeMinutes),
                attempt_count = 0,
                created_at = now
            });
            _db.SaveChanges();

            try
            {
                _email.Send(user.email, "Mã OTP khôi phục mật khẩu RecruitHub", BuildBody(otp));
            }
            catch (Exception ex)
            {
                Trace.TraceError("Gửi OTP thất bại cho user {0}: {1}", user.id, ex);
            }
        }

        public bool ResetPassword(string email, string otp, string newPassword)
        {
            email = (email ?? string.Empty).Trim();
            var user = _db.users.FirstOrDefault(u => u.email == email && u.status == UserStatus.Active);
            if (user == null) return false;

            var now = DateTime.Now;
            var record = _db.password_reset_otps
                .Where(o => o.user_id == user.id && o.used_at == null)
                .OrderByDescending(o => o.created_at)
                .FirstOrDefault();
            if (record == null || record.expires_at < now || record.attempt_count >= PasswordResetRules.MaxVerifyAttempts)
                return false;

            if (!BCrypt.Net.BCrypt.Verify(otp, record.otp_hash))
            {
                record.attempt_count++;
                if (record.attempt_count >= PasswordResetRules.MaxVerifyAttempts)
                    record.used_at = now;
                _db.SaveChanges();
                return false;
            }

            user.password_hash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.updated_at = now;
            foreach (var pending in _db.password_reset_otps.Where(o => o.user_id == user.id && o.used_at == null))
                pending.used_at = now;
            _db.SaveChanges();
            return true;
        }

        private static string GenerateOtp()
        {
            const uint range = 1000000;
            uint limit = uint.MaxValue - (uint.MaxValue % range);
            var bytes = new byte[4];
            uint value;
            using (var rng = new RNGCryptoServiceProvider())
            {
                do
                {
                    rng.GetBytes(bytes);
                    value = BitConverter.ToUInt32(bytes, 0);
                } while (value >= limit);
            }
            return (value % range).ToString("D6");
        }

        private static string BuildBody(string otp)
        {
            return "<div style=\"font-family:Arial,sans-serif;max-width:480px\">" +
                   "<h2>RecruitHub</h2><p>Mã OTP khôi phục mật khẩu của bạn là:</p>" +
                   "<p style=\"font-size:32px;font-weight:bold;letter-spacing:6px\">" + otp + "</p>" +
                   "<p>Mã có hiệu lực trong " + PasswordResetRules.OtpLifetimeMinutes +
                   " phút. Không chia sẻ mã này cho bất kỳ ai. Nếu bạn không yêu cầu, hãy bỏ qua email này.</p></div>";
        }
    }
}
