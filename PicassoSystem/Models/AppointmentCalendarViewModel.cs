using Application.DTOs.Employees;

namespace PicassoSystem.Models
{
    public class AppointmentCalendarViewModel
    {
        public IReadOnlyList<EmployeeListDto> Employees { get; set; } = Array.Empty<EmployeeListDto>();
        public string TimeZoneId { get; set; } = string.Empty;
    }
}
