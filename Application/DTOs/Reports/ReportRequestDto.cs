using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Reports
{
    public enum ReportType { Daily, Monthly, Yearly }

    public class ReportRequestDto
    {
        [EnumDataType(typeof(ReportType), ErrorMessage = "The field {0} is invalid.")]
        [Display(Name = "Type")]
        public ReportType Type { get; set; }
        public DateOnly? Date { get; set; }
        [Range(1, 12, ErrorMessage = "The field {0} must be between {1} and {2}.")]
        [Display(Name = "Month")]
        public int? Month { get; set; }
        [Range(1900, 9998, ErrorMessage = "The field {0} must be between {1} and {2}.")]
        [Display(Name = "Year")]
        public int? Year { get; set; }
    }
}
