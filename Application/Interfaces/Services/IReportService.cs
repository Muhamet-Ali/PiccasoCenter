using Application.DTOs.Reports;

namespace Application.Interfaces.Services
{
    public interface IReportService
    {
        Task<decimal> GetTotalTaxAsync(CancellationToken cancellationToken = default);
        Task<RevenueTrendDto> GetRevenueTrendAsync(CancellationToken cancellationToken = default);
        Task<ReportOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
        Task<ReportDto> GetReportAsync(ReportRequestDto request, CancellationToken cancellationToken = default);
    }
}
