using Application.DTOs.Appointments;
using Application.DTOs.Invoices;
using Application.DTOs.Reports;

namespace PicassoSystem.Models
{
    public class AdminDashboardViewModel
    {
        public DateTime RankingMonth { get; set; }
        public decimal? CurrentTaxRate { get; set; }
        public TaxRateEditDto TaxRateForm { get; set; } = new TaxRateEditDto();
        public string? TaxRateError { get; set; }
        public IReadOnlyList<TopEmployeeDto> TopEmployees { get; set; } = Array.Empty<TopEmployeeDto>();
        public bool TopEmployeesAllTime { get; set; }
        public DashboardSummaryDto Summary { get; set; } = new DashboardSummaryDto();
        public IReadOnlyList<LatestInvoiceDto> LatestInvoices { get; set; } = Array.Empty<LatestInvoiceDto>();
        public RevenueTrendDto Trend { get; set; } = new RevenueTrendDto();
        public IReadOnlyList<AppointmentListDto> TodayAppointments { get; set; } = Array.Empty<AppointmentListDto>();
    }
}
