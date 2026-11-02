using Application.DTOs.Appointments;
using Domain.Entities;

namespace Application.Interfaces.Repositories
{
    public interface IAppointmentRepository
    {
        Task<IReadOnlyList<AppointmentListDto>> GetUpcomingForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
        Task<int> GetUpcomingCountForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
        Task<bool> DeleteUpcomingForUserAsync(Guid id, Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AppointmentListDto>> GetWeekAsync(Guid? employeeId, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<Appointment?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default);
        Task<bool> HasOverlapAsync(Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc, Guid? excludedId, CancellationToken cancellationToken = default);
        Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default);
        void Remove(Appointment appointment);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
