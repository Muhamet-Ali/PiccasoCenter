using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Invoices
{
    public class TaxRateEditDto
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        [Range(typeof(decimal), "0", "100", ErrorMessage = "The field {0} must be between {1} and {2}.")]
        [Display(Name = "VAT rate (%)")]
        public decimal? TaxRate { get; set; }
    }
}
