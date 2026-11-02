using Application.DTOs.ServiceSessions;
using Domain.Entities;
using System.Data.Common;
namespace Application.Interfaces.Repositories
{
    public interface IServiceSessionRepository
    {
        Task<BarberCatalogDto> GetCatalogAsync(string? query, Guid? categoryId, int page, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BarberSessionHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<BarberDashboardDto?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<ServiceSession?> GetOpenTrackedAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<Service?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default);
        Task<DbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task AddAsync(ServiceSession session, CancellationToken cancellationToken = default);
        void RemoveItem(ServiceSessionItem item);
        Task AddItemAsync(ServiceSessionItem item, CancellationToken cancellationToken = default);
        Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default);
        Task AddInvoiceAsync(Invoice invoice, CancellationToken cancellationToken = default);
        Task<string> GetNextInvoiceNumberAsync(CancellationToken cancellationToken = default);
        Task<bool> HasInvoiceAsync(Guid sessionId, CancellationToken cancellationToken = default);
        Task<bool> IsCompletedByUserAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
        void RemoveOpenSession(ServiceSession session);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
