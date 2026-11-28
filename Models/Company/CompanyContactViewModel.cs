using System;

namespace recruitment_website.Models.Company
{
    public class CompanyContactViewModel
    {
        public string FullName { get; set; }
        public string Position { get; set; }
        public string Phone { get; set; }

        public static string SafeWebsiteUrl(string value)
        {
            Uri uri;
            if (string.IsNullOrWhiteSpace(value)
                || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri)
                || string.IsNullOrWhiteSpace(uri.Host)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return null;

            return value.Trim();
        }
    }
}
