using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Reports
{
    public enum ReportType { Daily, Monthly, Yearly }

    public class ReportRequestDto
    {
        [EnumDataType(typeof(ReportType))]
        public ReportType Type { get; set; }
        public DateOnly? Date { get; set; }
        [Range(1, 12)]
        public int? Month { get; set; }
        [Range(1900, 9998)]
        public int? Year { get; set; }
    }
}
