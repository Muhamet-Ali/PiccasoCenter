using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Services
{
    public class ServiceEditDto
    {
        [Required, StringLength(200)]
        [Display(Name = "Name")]
        public string NameEn { get; set; } = string.Empty;

        [Display(Name = "Category")]
        public Guid ServiceCategoryId { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        [Display(Name = "Price (excluding VAT)")]
        public decimal Price { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
