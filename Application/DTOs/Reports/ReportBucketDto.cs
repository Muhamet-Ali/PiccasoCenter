namespace Application.DTOs.Reports
{
    public class ReportBucketDto
    {
        public int Bucket { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal Tax { get; set; }
        public decimal GrossRevenue { get; set; }
        public int InvoiceCount { get; set; }
        public decimal Cash { get; set; }
        public decimal Card { get; set; }
    }
}
