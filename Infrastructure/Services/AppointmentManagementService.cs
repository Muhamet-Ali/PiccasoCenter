using Application.DTOs.Appointments;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace Infrastructure.Services
{
    public class AppointmentManagementService : IAppointmentManagementService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly AppDbContext _context;
        private readonly TimeProvider _timeProvider;

        public AppointmentManagementService(IAppointmentRepository appointmentRepository, AppDbContext context, TimeProvider timeProvider)
        {
            _appointmentRepository = appointmentRepository;
            _context = context;
            _timeProvider = timeProvider;
        }

        public async Task<IReadOnlyList<AppointmentListDto>> GetUpcomingForUserAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty) return Array.Empty<AppointmentListDto>();
            return await _appointmentRepository.GetUpcomingForUserAsync(userId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        public async Task<int> GetUpcomingCountForUserAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty) return 0;
            return await _appointmentRepository.GetUpcomingCountForUserAsync(userId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        public async Task<bool> DeleteUpcomingForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty || userId == Guid.Empty) return false;
            return await _appointmentRepository.DeleteUpcomingForUserAsync(id, userId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        public async Task<IReadOnlyList<AppointmentListDto>> GetWeekAsync(Guid? employeeId, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            if (endsAtUtc <= startsAtUtc || endsAtUtc - startsAtUtc > TimeSpan.FromDays(8))
                throw new ValidationException("Please select a valid week.");
            if (employeeId == Guid.Empty)
                employeeId = null;
            return await _appointmentRepository.GetWeekAsync(employeeId, startsAtUtc, endsAtUtc, cancellationToken);
        }

        public async Task<AppointmentWeekSummaryDto> GetCurrentWeekSummaryAsync(CancellationToken cancellationToken = default)
        {
            // Takvimle aynı hafta: Abu Dabi (UTC+4) saatine göre pazartesi başlar.
            var today = _timeProvider.GetUtcNow().UtcDateTime.AddHours(4).Date;
            var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            var weekStartUtc = DateTime.SpecifyKind(weekStart.AddHours(-4), DateTimeKind.Utc);
            var appointments = await _appointmentRepository.GetWeekAsync(null, weekStartUtc, weekStartUtc.AddDays(7), cancellationToken);
            var busiest = appointments
                .GroupBy(appointment => appointment.StartsAt.AddHours(4).Date)
                .OrderByDescending(group => group.Count()).ThenBy(group => group.Key)
                .FirstOrDefault();
            return new AppointmentWeekSummaryDto
            {
                Today = appointments.Where(appointment => appointment.StartsAt.AddHours(4).Date == today).ToList(),
                WeekCount = appointments.Count,
                BusiestDay = busiest?.Key,
                BusiestDayCount = busiest?.Count() ?? 0
            };
        }

        public async Task<Guid> CreateAsync(AppointmentEditDto dto, CancellationToken cancellationToken = default)
        {
            Validate(dto);
            // Çakışma kontrolü ve kayıt aynı transaction içinde kalır; eşzamanlı rezervasyonlar korunur.
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await ValidateAvailabilityAsync(dto, null, cancellationToken);
            var appointment = new Appointment
            {
                Id = Guid.NewGuid(),
                EmployeeId = dto.EmployeeId,
                StartsAt = dto.StartsAt!.Value.UtcDateTime,
                EndsAt = dto.EndsAt!.Value.UtcDateTime,
                CustomerName = Clean(dto.CustomerName),
                CustomerPhone = Clean(dto.CustomerPhone)
            };
            await _appointmentRepository.AddAsync(appointment, cancellationToken);
            await _appointmentRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return appointment.Id;
        }

        public async Task<bool> UpdateAsync(Guid id, AppointmentEditDto dto, CancellationToken cancellationToken = default)
        {
            Validate(dto);
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var appointment = await _appointmentRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (appointment == null)
                return false;
            await ValidateAvailabilityAsync(dto, id, cancellationToken);
            appointment.EmployeeId = dto.EmployeeId;
            appointment.StartsAt = dto.StartsAt!.Value.UtcDateTime;
            appointment.EndsAt = dto.EndsAt!.Value.UtcDateTime;
            appointment.CustomerName = Clean(dto.CustomerName);
            appointment.CustomerPhone = Clean(dto.CustomerPhone);
            appointment.UpdatedAt = DateTime.UtcNow;
            await _appointmentRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var appointment = await _appointmentRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (appointment == null)
                return false;
            _appointmentRepository.Remove(appointment);
            await _appointmentRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static void Validate(AppointmentEditDto dto)
        {
            Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
            if (dto.EmployeeId == Guid.Empty)
                throw new ValidationException("Please select a barber.");
            if (dto.EndsAt!.Value - dto.StartsAt!.Value < TimeSpan.FromHours(1))
                throw new ValidationException("Appointments must last at least one hour.");
        }

        // Boş müşteri bilgisi veritabanına NULL olarak yazılır.
        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task ValidateAvailabilityAsync(AppointmentEditDto dto, Guid? excludedId, CancellationToken cancellationToken)
        {
            if (!await _appointmentRepository.EmployeeExistsAsync(dto.EmployeeId, cancellationToken))
                throw new ValidationException("The selected barber no longer exists.");
            if (await _appointmentRepository.HasOverlapAsync(dto.EmployeeId, dto.StartsAt!.Value.UtcDateTime, dto.EndsAt!.Value.UtcDateTime, excludedId, cancellationToken))
                throw new ValidationException("This barber already has an appointment in that time range. Please choose another time.");
        }
    }
}
