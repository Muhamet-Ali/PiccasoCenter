using Application.DTOs.Services;
using Domain.Entities;

namespace Application.Interfaces.Repositories
{
    public interface IServiceRepository
    {
        Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Service?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task AddAsync(Service service, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
