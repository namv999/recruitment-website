using System;
using System.Configuration;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace recruitment_website.Services
{
    public class SmtpEmailService : IEmailService
    {
        public void Send(string to, string subject, string htmlBody)
        {
            bool enabled;
            bool.TryParse(ConfigurationManager.AppSettings["Smtp:Enabled"], out enabled);
            if (!enabled)
            {
                Trace.WriteLine("[EMAIL-DEV] To=" + to + " | " + subject + Environment.NewLine + htmlBody);
                return;
            }

            string host = ConfigurationManager.AppSettings["Smtp:Host"];
            int port = int.Parse(ConfigurationManager.AppSettings["Smtp:Port"] ?? "587");
            string user = ConfigurationManager.AppSettings["Smtp:User"];
            string password = ConfigurationManager.AppSettings["Smtp:Password"];
            string fromName = ConfigurationManager.AppSettings["Smtp:FromName"] ?? "RecruitHub";

            using (var client = new SmtpClient(host, port))
            {
                client.EnableSsl = true;
                client.Credentials = new NetworkCredential(user, password);
                client.DeliveryMethod = SmtpDeliveryMethod.Network;
                client.Timeout = 15000;

                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(user, fromName, Encoding.UTF8);
                    message.To.Add(to);
                    message.Subject = subject;
                    message.SubjectEncoding = Encoding.UTF8;
                    message.Body = htmlBody;
                    message.BodyEncoding = Encoding.UTF8;
                    message.IsBodyHtml = true;
                    client.Send(message);
                }
            }
        }
    }
}
