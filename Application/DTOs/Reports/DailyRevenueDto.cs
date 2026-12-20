namespace Application.DTOs.Reports
{
    public class DailyRevenueDto
    {
        public DateTime Date { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal Tax { get; set; }
        public decimal GrossRevenue { get; set; }
        public int InvoiceCount { get; set; }
    }
}
