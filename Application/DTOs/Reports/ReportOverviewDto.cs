namespace Application.DTOs.Reports
{
    public class ReportOverviewDto
    {
        public ReportBucketDto Totals { get; set; } = new ReportBucketDto();
        public RevenueTrendDto Trend { get; set; } = new RevenueTrendDto();
        public IReadOnlyList<int> WeekdayInvoiceCounts { get; set; } = Array.Empty<int>();
        public IReadOnlyList<CategoryRevenueDto> Categories { get; set; } = Array.Empty<CategoryRevenueDto>();
        public IReadOnlyList<EmployeePerformanceDto> Employees { get; set; } = Array.Empty<EmployeePerformanceDto>();
        public IReadOnlyList<ServiceAnalysisDto> TopServices { get; set; } = Array.Empty<ServiceAnalysisDto>();
    }
}
