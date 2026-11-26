namespace recruitment_website.Models.Company
{
    public class CompanyProfileViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string TaxCode { get; set; }
        public string LogoUrl { get; set; }
        public string Website { get; set; }
        public string Industry { get; set; }
        public string CompanySizeText { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string Description { get; set; }
        public bool IsVerified { get; set; }
        public string MemberRoleLabel { get; set; }
        public bool CanEdit { get; set; }
    }
}
