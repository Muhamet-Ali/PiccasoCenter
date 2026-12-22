namespace Application.DTOs.Services
{
    public class ServiceListDto
    {
        public Guid Id { get; set; }
        public Guid CategoryId { get; set; }
        public bool CategoryIsActive { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryNameAr { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
    }
}
