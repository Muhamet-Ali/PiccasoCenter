using Application.DTOs.Reports;

namespace Application.Interfaces.Repositories
{
    public interface IReportRepository
    {
        Task<System.Data.Common.DbTransaction> BeginReadTransactionAsync(CancellationToken cancellationToken = default);
        Task<decimal> GetTotalTaxAsync(DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeRevenueAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeQuantitiesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ServiceAnalysisDto>> GetTopServicesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BusyHourDto>> GetBusyHoursAsync(DateTime startsAtUtc, DateTime endsAtUtc, DateTime completedBeforeUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ReportBucketDto>> GetRevenueAsync(ReportType type, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<ReportBucketDto> GetTotalsAsync(DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DailyRevenueDto>> GetDailyRevenueAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CategoryRevenueDto>> GetCategoryRevenueAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ReportBucketDto>> GetPaymentsAsync(ReportType type, DateTime startsAtUtc, DateTime endsAtUtc, DateTime completedBeforeUtc, CancellationToken cancellationToken = default);
    }
}
