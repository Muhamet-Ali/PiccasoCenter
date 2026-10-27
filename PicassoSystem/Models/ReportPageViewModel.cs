using Application.DTOs.Reports;

namespace PicassoSystem.Models
{
    public class ReportPageViewModel
    {
        public ReportRequestDto Request { get; set; } = new ReportRequestDto();
        public ReportDto? Report { get; set; }
    }
}
