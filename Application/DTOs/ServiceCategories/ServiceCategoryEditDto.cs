using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.ServiceCategories
{
    public class ServiceCategoryEditDto
    {
        [Required, StringLength(200)]
        [Display(Name = "Name")]
        public string NameEn { get; set; } = string.Empty;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
