using System.ComponentModel.DataAnnotations;

namespace recruitment_website.Models.Company
{
    public class CompanyEditViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên công ty")]
        [StringLength(255, ErrorMessage = "Tên công ty tối đa 255 ký tự")]
        [Display(Name = "Tên công ty")]
        public string Name { get; set; }

        [StringLength(20, ErrorMessage = "Mã số thuế tối đa 20 ký tự")]
        [Display(Name = "Mã số thuế")]
        public string TaxCode { get; set; }

        [StringLength(255, ErrorMessage = "Website tối đa 255 ký tự")]
        [Display(Name = "Website")]
        public string Website { get; set; }

        [StringLength(150, ErrorMessage = "Lĩnh vực tối đa 150 ký tự")]
        [Display(Name = "Lĩnh vực")]
        public string Industry { get; set; }

        [Display(Name = "Quy mô")]
        public string CompanySize { get; set; }

        [StringLength(100, ErrorMessage = "Thành phố tối đa 100 ký tự")]
        [Display(Name = "Thành phố")]
        public string City { get; set; }

        [StringLength(500, ErrorMessage = "Địa chỉ tối đa 500 ký tự")]
        [Display(Name = "Địa chỉ")]
        public string Address { get; set; }

        [StringLength(5000, ErrorMessage = "Giới thiệu tối đa 5000 ký tự")]
        [Display(Name = "Giới thiệu công ty")]
        public string Description { get; set; }

        [StringLength(150, ErrorMessage = "Họ tên tối đa 150 ký tự")]
        [Display(Name = "Họ và tên")]
        public string MemberFullName { get; set; }

        [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự")]
        [Display(Name = "Chức vụ")]
        public string MemberPosition { get; set; }

        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [RegularExpression(@"^\+?[0-9]{9,11}$", ErrorMessage = "Số điện thoại phải có 9–11 chữ số, có thể bắt đầu bằng dấu +.")]
        [Display(Name = "Số điện thoại")]
        public string MemberPhone { get; set; }

        public bool RemoveLogo { get; set; }
        public string CurrentLogoUrl { get; set; }
        public bool TaxCodeLocked { get; set; }
    }
}
