namespace recruitment_website.Services
{
    public interface IEmailService
    {
        void Send(string to, string subject, string htmlBody);
    }
}
