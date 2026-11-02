using Application.DTOs.Employees;
using Application.Interfaces.Repositories;
using Infrastructure.Data;
using Domain.Enums;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<EmployeeEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Employees.AsNoTracking()
                .Where(employee => employee.Id == id)
                .Join(_context.Users.AsNoTracking(), employee => employee.AppUserId, user => user.Id,
                    (employee, user) => new EmployeeEditDto
                    {
                        Name = employee.Name,
                        UserName = user.UserName ?? string.Empty
                    })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<Employee?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Employees.SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);
        }

        public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            await _context.Employees.AddAsync(employee, cancellationToken);
        }

        public async Task<bool> HasHistoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking().AnyAsync(session => session.EmployeeId == id
                && (session.Status != Domain.Enums.ServiceSessionStatus.Open || session.Invoice != null), cancellationToken);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<EmployeeListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Employees
                .AsNoTracking()
                .OrderBy(employee => employee.Name)
                .ThenBy(employee => employee.Id)
                .Select(employee => new EmployeeListDto
                {
                    Id = employee.Id,
                    Name = employee.Name,
                    InvoiceCount = employee.ServiceSessions.Count(session =>
                        session.Status == ServiceSessionStatus.Completed && session.Invoice != null),
                    IsActive = employee.IsActive
                })
                .ToListAsync(cancellationToken);
        }
    }
}
