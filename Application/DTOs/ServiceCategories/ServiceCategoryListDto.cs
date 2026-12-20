namespace Application.DTOs.ServiceCategories
{
    public class ServiceCategoryListDto
    {
        public Guid Id { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int ServiceCount { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public decimal PriceTotal { get; set; }
    }
}
