namespace recruitment_website.Models.Company
{
    public class CompanyListItemViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string LogoUrl { get; set; }
        public string Industry { get; set; }
        public string City { get; set; }
        public string CompanySizeText { get; set; }
        public bool IsVerified { get; set; }
        public int OpenJobCount { get; set; }
    }
}
