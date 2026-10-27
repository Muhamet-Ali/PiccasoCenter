namespace Application.DTOs.Employees
{
    public class EmployeeListDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int InvoiceCount { get; set; }
        public bool IsActive { get; set; }
    }
}
