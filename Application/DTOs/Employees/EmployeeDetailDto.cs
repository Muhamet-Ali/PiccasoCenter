using Application.DTOs.Appointments;
using Application.DTOs.Invoices;

namespace Application.DTOs.Employees
{
    public class EmployeeDetailDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public IReadOnlyList<InvoiceListDto> Invoices { get; set; } = Array.Empty<InvoiceListDto>();
        public IReadOnlyList<AppointmentListDto> UpcomingAppointments { get; set; } = Array.Empty<AppointmentListDto>();
    }
}
