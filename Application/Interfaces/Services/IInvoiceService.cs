using Application.DTOs.Invoices;

namespace Application.Interfaces.Services
{
    public interface IInvoiceService
    {
        Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default);
        Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LatestInvoiceDto>> GetLatestFiveAsync(CancellationToken cancellationToken = default);
    }
}

