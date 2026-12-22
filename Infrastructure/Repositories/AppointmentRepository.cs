using Application.DTOs.Appointments;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly AppDbContext _context;

        public AppointmentRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Appointment> UpcomingForUserQuery(Guid userId, DateTime utcNow)
        {
            return _context.Appointments.AsNoTracking()
                .Where(appointment => appointment.Employee.AppUserId == userId && appointment.Employee.IsActive
                    && appointment.StartsAt > utcNow);
        }

        public async Task<IReadOnlyList<AppointmentListDto>> GetUpcomingForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            return await UpcomingForUserQuery(userId, utcNow)
                .OrderBy(appointment => appointment.StartsAt).ThenBy(appointment => appointment.Id)
                .Select(appointment => new AppointmentListDto
                {
                    Id = appointment.Id,
                    EmployeeId = appointment.EmployeeId,
                    EmployeeName = appointment.Employee.Name,
                    StartsAt = DateTime.SpecifyKind(appointment.StartsAt, DateTimeKind.Utc),
                    EndsAt = DateTime.SpecifyKind(appointment.EndsAt, DateTimeKind.Utc),
                    CustomerName = appointment.CustomerName,
                    CustomerPhone = appointment.CustomerPhone
                }).ToListAsync(cancellationToken);
        }

        public async Task<int> GetUpcomingCountForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            return await UpcomingForUserQuery(userId, utcNow).CountAsync(cancellationToken);
        }

        public async Task<bool> DeleteUpcomingForUserAsync(Guid id, Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            // Sahiplik ve gelecek zaman şartı silme SQL'inin de parçasıdır; kontrol ile silme arasında yetki açığı bırakılmaz.
            return await UpcomingForUserQuery(userId, utcNow).Where(appointment => appointment.Id == id)
                .ExecuteDeleteAsync(cancellationToken) > 0;
        }

        public async Task<IReadOnlyList<AppointmentListDto>> GetWeekAsync(Guid? employeeId, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.Appointments.AsNoTracking()
                .Where(appointment => appointment.Employee.IsActive && (!employeeId.HasValue || appointment.EmployeeId == employeeId.Value)
                    && appointment.StartsAt < endsAtUtc && appointment.EndsAt > startsAtUtc)
                .OrderBy(appointment => appointment.StartsAt).ThenBy(appointment => appointment.Id)
                .Select(appointment => new AppointmentListDto
                {
                    Id = appointment.Id,
                    EmployeeId = appointment.EmployeeId,
                    EmployeeName = appointment.Employee.Name,
                    StartsAt = DateTime.SpecifyKind(appointment.StartsAt, DateTimeKind.Utc),
                    EndsAt = DateTime.SpecifyKind(appointment.EndsAt, DateTimeKind.Utc),
                    CustomerName = appointment.CustomerName,
                    CustomerPhone = appointment.CustomerPhone
                }).ToListAsync(cancellationToken);
        }

        public async Task<Appointment?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Appointments.SingleOrDefaultAsync(appointment => appointment.Id == id, cancellationToken);
        }

        public async Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default)
        {
            return await _context.Employees.AsNoTracking().AnyAsync(employee => employee.Id == employeeId && employee.IsActive, cancellationToken);
        }

        public async Task<bool> HasOverlapAsync(Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc, Guid? excludedId, CancellationToken cancellationToken = default)
        {
            return await _context.Appointments.AsNoTracking()
                .AnyAsync(appointment => appointment.EmployeeId == employeeId && appointment.Id != excludedId
                    && appointment.StartsAt < endsAtUtc && appointment.EndsAt > startsAtUtc, cancellationToken);
        }

        public async Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default)
        {
            await _context.Appointments.AddAsync(appointment, cancellationToken);
        }

        public void Remove(Appointment appointment)
        {
            _context.Appointments.Remove(appointment);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
