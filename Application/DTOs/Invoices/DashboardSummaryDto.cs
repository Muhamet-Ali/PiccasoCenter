namespace Application.DTOs.Invoices
{
    public class DashboardSummaryDto
    {
        public decimal GrossRevenue { get; set; }
        public decimal TotalTax { get; set; }
        public decimal EmployeeRevenue { get; set; }
        public int InvoiceCount { get; set; }
    }
}
