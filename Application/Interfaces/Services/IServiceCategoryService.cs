using Application.DTOs.ServiceCategories;

namespace Application.Interfaces.Services
{
    public interface IServiceCategoryService
    {
        Task<IReadOnlyList<ServiceCategoryListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ServiceCategoryEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Guid> CreateAsync(ServiceCategoryEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(Guid id, ServiceCategoryEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> HardDeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
