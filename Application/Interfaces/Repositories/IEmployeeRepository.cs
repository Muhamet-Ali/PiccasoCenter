using Application.DTOs.Employees;
using Domain.Entities;

namespace Application.Interfaces.Repositories
{
    public interface IEmployeeRepository
    {
        Task<EmployeeEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<EmployeeDetailDto?> GetDetailsByIdAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken = default);
        Task<Employee?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
        Task<bool> HasHistoryAsync(Guid id, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeeListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeeActivityDto>> GetActivityAsync(DateTime monthStartUtc, DateTime monthEndUtc, CancellationToken cancellationToken = default);
    }
}
