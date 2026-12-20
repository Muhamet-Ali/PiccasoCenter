namespace Application.DTOs.Employees
{
    public class EmployeeActivityDto
    {
        public Guid EmployeeId { get; set; }
        public decimal MonthRevenue { get; set; }
        public DateTime? LastInvoiceAt { get; set; }
    }
}
