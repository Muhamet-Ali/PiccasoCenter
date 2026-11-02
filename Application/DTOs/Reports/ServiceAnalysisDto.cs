namespace Application.DTOs.Reports
{
    public class ServiceAnalysisDto
    {
        public Guid ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string ServiceNameAr { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal NetRevenue { get; set; }
    }
}
