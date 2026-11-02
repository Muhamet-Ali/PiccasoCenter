namespace Application.DTOs.Reports
{
    public class ReportDto
    {
        public ReportRequestDto Request { get; set; } = new ReportRequestDto();
        public DateTime StartsAtLocal { get; set; }
        public DateTime EndsAtLocal { get; set; }
        public bool IsPartial { get; set; }
        public decimal CollectedAmount { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal AmountAfterAllocation { get; set; }
        public ReportBucketDto Totals { get; set; } = new ReportBucketDto();
        public IReadOnlyList<ReportBucketDto> Buckets { get; set; } = Array.Empty<ReportBucketDto>();
        public IReadOnlyList<EmployeePerformanceDto> Employees { get; set; } = Array.Empty<EmployeePerformanceDto>();
        public IReadOnlyList<EmployeePerformanceDto> MostServicesEmployees { get; set; } = Array.Empty<EmployeePerformanceDto>();
        public IReadOnlyList<ServiceAnalysisDto> TopServices { get; set; } = Array.Empty<ServiceAnalysisDto>();
        public IReadOnlyList<BusyHourDto> BusyHours { get; set; } = Array.Empty<BusyHourDto>();
    }
}
