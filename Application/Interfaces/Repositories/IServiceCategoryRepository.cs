using Application.DTOs.ServiceCategories;
using Domain.Entities;

namespace Application.Interfaces.Repositories
{
    public interface IServiceCategoryRepository
    {
        Task<IReadOnlyList<ServiceCategoryListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ServiceCategoryEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ServiceCategory?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task AddAsync(ServiceCategory category, CancellationToken cancellationToken = default);
        Task<bool> HasServicesAsync(Guid id, CancellationToken cancellationToken = default);
        void Remove(ServiceCategory category);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
