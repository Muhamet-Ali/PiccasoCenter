namespace Application.DTOs.Invoices
{
    public class TopEmployeeDto
    {
        public string EmployeeName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int InvoiceCount { get; set; }
    }
}
