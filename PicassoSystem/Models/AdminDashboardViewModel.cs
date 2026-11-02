using Application.DTOs.Invoices;

namespace PicassoSystem.Models
{
    public class AdminDashboardViewModel
    {
        public DateTime RankingMonth { get; set; }
        public decimal? CurrentTaxRate { get; set; }
        public TaxRateEditDto TaxRateForm { get; set; } = new TaxRateEditDto();
        public string? TaxRateError { get; set; }
        public IReadOnlyList<TopEmployeeDto> TopEmployees { get; set; } = Array.Empty<TopEmployeeDto>();
        public DashboardSummaryDto Summary { get; set; } = new DashboardSummaryDto();
        public IReadOnlyList<LatestInvoiceDto> LatestInvoices { get; set; } = Array.Empty<LatestInvoiceDto>();
    }
}
