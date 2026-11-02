using Application.DTOs.ServiceSessions;
using Domain.Enums;
namespace Application.Interfaces.Services
{
    public interface IServiceSessionService
    {
        Task<BarberCatalogDto> GetCatalogAsync(string? query, Guid? categoryId, int page, CancellationToken cancellationToken = default);
        Task ChangeQuantityAsync(Guid userId, Guid sessionId, Guid serviceId, int quantity, int expectedQuantity, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BarberSessionHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<BarberDashboardDto?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
        Task StartAsync(Guid userId, string? customerName, CancellationToken cancellationToken = default);
        Task AddItemAsync(Guid userId, Guid sessionId, Guid serviceId, int quantity, int expectedQuantity, CancellationToken cancellationToken = default);
        Task RemoveItemAsync(Guid userId, Guid sessionId, Guid serviceId, CancellationToken cancellationToken = default);
        Task CompleteAsync(Guid userId, Guid sessionId, PaymentMethod paymentMethod, CancellationToken cancellationToken = default);
        Task<bool> CancelAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
    }
}
