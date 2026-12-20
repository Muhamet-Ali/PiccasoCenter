using Application.DTOs.Employees;
using Microsoft.AspNetCore.Identity;

namespace Application.Interfaces.Services
{
    public interface IEmployeeService
    {
        Task<EmployeeEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<EmployeeDetailDto?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<IdentityResult> CreateAsync(EmployeeEditDto dto, CancellationToken cancellationToken = default);
        Task<IdentityResult> UpdateAsync(Guid id, EmployeeEditDto dto, CancellationToken cancellationToken = default);
        Task<IdentityResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeeListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EmployeeActivityDto>> GetMonthlyActivityAsync(CancellationToken cancellationToken = default);
    }
}
