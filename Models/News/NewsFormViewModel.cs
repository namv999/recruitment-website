using System.ComponentModel.DataAnnotations;
using System.Web;

namespace recruitment_website.Models.News
{
    public class NewsFormViewModel
    {
        public long? Id { get; set; }

        [Required, StringLength(255)]
        [Display(Name = "Tiêu đề")]
        public string Title { get; set; }

        [StringLength(500)]
        [Display(Name = "Tóm tắt")]
        public string Summary { get; set; }

        [Required, StringLength(20000)]
        [Display(Name = "Nội dung")]
        public string Content { get; set; }

        public string CoverImageUrl { get; set; }

        [Display(Name = "Ảnh bìa")]
        public HttpPostedFileBase CoverImage { get; set; }
    }
}
