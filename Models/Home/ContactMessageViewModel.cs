using System.ComponentModel.DataAnnotations;

namespace recruitment_website.Models.Home
{
    public class ContactMessageViewModel
    {
        [Required, StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string Name { get; set; }

        [Required, EmailAddress, StringLength(254)]
        [Display(Name = "Địa chỉ Email")]
        public string Email { get; set; }

        [Required, StringLength(600)]
        [Display(Name = "Nội dung tin nhắn")]
        public string Message { get; set; }
    }
}
