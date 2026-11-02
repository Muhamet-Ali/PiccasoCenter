using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.ServiceCategories
{
    public class ServiceCategoryEditDto
    {
        [Required(ErrorMessage = "The {0} field is required."), StringLength(200, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "English name")]
        public string NameEn { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "Arabic name")]
        public string? NameAr { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
