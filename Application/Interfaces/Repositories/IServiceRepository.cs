using Application.DTOs.Services;
using Domain.Entities;

namespace Application.Interfaces.Repositories
{
    public interface IServiceRepository
    {
        Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ServiceSalesDto>> GetSoldQuantitiesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Service?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task AddAsync(Service service, CancellationToken cancellationToken = default);
        Task<bool> IsInUseAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> HasHistoryAsync(Guid id, CancellationToken cancellationToken = default);
        void Remove(Service service);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
