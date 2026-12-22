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
        [StringLength(200, ErrorMessage = "Customer name cannot exceed 200 characters.")]
        public string? CustomerName { get; set; }
        [StringLength(30, ErrorMessage = "Phone number cannot exceed 30 characters.")]
        [RegularExpression(@"^\s*\+?[0-9\s\-()]{5,30}\s*$", ErrorMessage = "Please enter a valid phone number.")]
        public string? CustomerPhone { get; set; }
    }
}
