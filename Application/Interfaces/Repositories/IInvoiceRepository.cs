using Application.DTOs.Invoices;

namespace Application.Interfaces.Repositories
{
    public interface IInvoiceRepository
    {
        Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default);
        Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LatestInvoiceDto>> GetLatestFiveAsync(CancellationToken cancellationToken = default);
    }
}

