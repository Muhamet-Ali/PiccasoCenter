namespace Application.DTOs.Appointments
{
    public class AppointmentWeekSummaryDto
    {
        public IReadOnlyList<AppointmentListDto> Today { get; set; } = Array.Empty<AppointmentListDto>();
        public int WeekCount { get; set; }
        public DateTime? BusiestDay { get; set; }
        public int BusiestDayCount { get; set; }
    }
}
