using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Appointments
{
    public class AppointmentEditDto
    {
        public Guid EmployeeId { get; set; }
        [Required(ErrorMessage = "Start time is required.")]
        public DateTimeOffset? StartsAt { get; set; }
        [Required(ErrorMessage = "End time is required.")]
        public DateTimeOffset? EndsAt { get; set; }
    }
}
