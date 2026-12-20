using Application.DTOs.Appointments;

namespace Application.Interfaces.Services
{
    public interface IAppointmentManagementService
    {
        Task<IReadOnlyList<AppointmentListDto>> GetUpcomingForUserAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<int> GetUpcomingCountForUserAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<bool> DeleteUpcomingForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AppointmentListDto>> GetWeekAsync(Guid? employeeId, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default);
        Task<AppointmentWeekSummaryDto> GetCurrentWeekSummaryAsync(CancellationToken cancellationToken = default);
        Task<Guid> CreateAsync(AppointmentEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(Guid id, AppointmentEditDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
