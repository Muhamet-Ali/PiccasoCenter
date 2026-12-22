using Application.DTOs.Employees;
using Application.DTOs.Appointments;
using Application.DTOs.Invoices;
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
                .Where(employee => employee.Id == id && employee.IsActive)
                .Join(_context.Users.AsNoTracking(), employee => employee.AppUserId, user => user.Id,
                    (employee, user) => new EmployeeEditDto
                    {
                        Name = employee.Name,
                        UserName = user.UserName ?? string.Empty
                    })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<EmployeeDetailDto?> GetDetailsByIdAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            return await _context.Employees.AsNoTracking()
                .Where(employee => employee.Id == id && employee.IsActive)
                .Select(employee => new EmployeeDetailDto
                {
                    Id = employee.Id,
                    Name = employee.Name,
                    UserName = _context.Users.Where(user => user.Id == employee.AppUserId)
                        .Select(user => user.UserName).SingleOrDefault() ?? string.Empty,
                    IsActive = employee.IsActive,
                    Invoices = employee.ServiceSessions.Where(session => session.Invoice != null)
                        .OrderByDescending(session => session.Invoice!.IssuedAt)
                        .ThenByDescending(session => session.Invoice!.CreatedAt)
                        .ThenByDescending(session => session.Invoice!.Id)
                        .Select(session => new InvoiceListDto
                        {
                            Id = session.Invoice!.Id,
                            InvoiceNumber = session.Invoice.InvoiceNumber,
                            IssuedAt = DateTime.SpecifyKind(session.Invoice.IssuedAt, DateTimeKind.Utc),
                            EmployeeName = employee.Name,
                            CustomerName = session.CustomerName,
                            Subtotal = session.Subtotal,
                            TaxAmount = session.TaxAmount,
                            TotalAmount = session.TotalAmount
                        }).ToList(),
                    UpcomingAppointments = employee.Appointments.Where(appointment => appointment.EndsAt > utcNow)
                        .OrderBy(appointment => appointment.StartsAt).ThenBy(appointment => appointment.Id)
                        .Select(appointment => new AppointmentListDto
                        {
                            Id = appointment.Id,
                            EmployeeId = appointment.EmployeeId,
                            EmployeeName = employee.Name,
                            StartsAt = DateTime.SpecifyKind(appointment.StartsAt, DateTimeKind.Utc),
                            EndsAt = DateTime.SpecifyKind(appointment.EndsAt, DateTimeKind.Utc),
                            CustomerName = appointment.CustomerName,
                            CustomerPhone = appointment.CustomerPhone
                        }).ToList()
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

        public async Task<IReadOnlyList<EmployeeActivityDto>> GetActivityAsync(DateTime monthStartUtc, DateTime monthEndUtc, CancellationToken cancellationToken = default)
        {
            return await _context.Employees
                .AsNoTracking()
                .Select(employee => new EmployeeActivityDto
                {
                    EmployeeId = employee.Id,
                    MonthRevenue = employee.ServiceSessions
                        .Where(session => session.Status == ServiceSessionStatus.Completed
                            && session.CompletedAt >= monthStartUtc && session.CompletedAt < monthEndUtc)
                        .Sum(session => (decimal?)session.Subtotal) ?? 0m,
                    LastInvoiceAt = employee.ServiceSessions
                        .Where(session => session.Status == ServiceSessionStatus.Completed && session.Invoice != null)
                        .Max(session => (DateTime?)session.Invoice!.IssuedAt)
                })
                .ToListAsync(cancellationToken);
        }
    }
}
