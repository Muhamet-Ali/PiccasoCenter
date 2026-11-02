using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Services
{
    public class ServiceEditDto
    {
        [Required(ErrorMessage = "The {0} field is required."), StringLength(200, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "English name")]
        public string NameEn { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "Arabic name")]
        public string? NameAr { get; set; }

        [Display(Name = "Category")]
        public Guid ServiceCategoryId { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "The field {0} must be between {1} and {2}.")]
        [Display(Name = "Price incl. VAT")]
        public decimal Price { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
