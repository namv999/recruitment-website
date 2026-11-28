using System.ComponentModel.DataAnnotations;

namespace recruitment_website.Models.Job
{
    /// <summary>Tiêu chí của một kỹ năng gắn với tin tuyển dụng.</summary>
    public class JobSkillCriteriaViewModel
    {
        public int SkillId { get; set; }

        public string SkillName { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn mức độ kỹ năng.")]
        public string Importance { get; set; }

        [Range(1, 10, ErrorMessage = "Trọng số phải từ 1 đến 10.")]
        public int Weight { get; set; }

        [Range(1, 5, ErrorMessage = "Mức thành thạo tối thiểu phải từ 1 đến 5.")]
        public int MinProficiency { get; set; }

        public decimal MinYears { get; set; }
    }
}
