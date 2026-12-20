namespace Application.DTOs.Reports
{
    public class RevenueTrendDto
    {
        public DateTime TodayLocal { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal MonthRevenue { get; set; }
        public IReadOnlyList<DailyRevenueDto> Days { get; set; } = Array.Empty<DailyRevenueDto>();
    }
}
