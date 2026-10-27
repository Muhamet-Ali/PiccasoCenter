namespace Application.DTOs.Reports
{
    public class EmployeePerformanceDto
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal NetRevenue { get; set; }
        public int InvoiceCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal AverageInvoiceAmount { get; set; }
    }
}
