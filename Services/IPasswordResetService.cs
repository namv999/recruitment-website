namespace recruitment_website.Services
{
    public interface IPasswordResetService
    {
        void RequestOtp(string email);
        bool ResetPassword(string email, string otp, string newPassword);
    }
}
