using System.ComponentModel.DataAnnotations;

namespace HRMS.web.Models
{
    public class ApplicationVM
    {
        [Required(ErrorMessage ="Enter full Name.")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "Enter Email Id.")]
        [EmailAddress(ErrorMessage = "Enter a valid Email Id.")]
        public string? ApplicantEmail { get; set; }

        [Required(ErrorMessage = "Enter Phone Number.")]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit mobile number.")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Enter Total Number of Experience in Years")]
        public string? Experience { get; set; }

        [Required(ErrorMessage = "Enter your Skill.")]
        public string? Skills { get; set; }

        [Required(ErrorMessage = "Enter Your Resume.")]
        public IFormFile? ResumeFile { get; set; }


        public string? CoverLetter { get; set; }

    }
}
