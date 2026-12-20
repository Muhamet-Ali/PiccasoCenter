using Application.DTOs.Services;

namespace Application.Interfaces.Services
{
    public interface IServiceService
    {
        Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ServiceSalesDto>> GetMonthlySalesAsync(CancellationToken cancellationToken = default);
        Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Guid> CreateAsync(ServiceEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(Guid id, ServiceEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> HardDeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
