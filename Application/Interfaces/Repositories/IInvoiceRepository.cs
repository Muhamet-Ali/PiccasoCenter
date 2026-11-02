using Application.DTOs.Invoices;

namespace Application.Interfaces.Repositories
{
    public interface IInvoiceRepository
    {
        Task<IReadOnlyList<InvoiceVatAuditRowDto>> GetVatAuditRowsAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<InvoiceListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<InvoiceDetailDto?> GetByIdAsync(Guid id, Guid? employeeUserId, CancellationToken cancellationToken = default);
        Task<InvoiceDetailDto?> GetCompletedBySessionIdAsync(Guid serviceSessionId, Guid? employeeUserId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default);
        Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LatestInvoiceDto>> GetLatestFiveAsync(CancellationToken cancellationToken = default);
    }
}

