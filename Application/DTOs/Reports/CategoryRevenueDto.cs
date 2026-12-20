namespace Application.DTOs.Reports
{
    public class CategoryRevenueDto
    {
        public Guid CategoryId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal NetRevenue { get; set; }
    }
}
