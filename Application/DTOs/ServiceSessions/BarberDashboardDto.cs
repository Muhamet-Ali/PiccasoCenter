namespace Application.DTOs.ServiceSessions
{
    public class BarberDashboardDto
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; } = "";
        public BarberSessionDto? Session { get; set; }
        public List<BarberServiceDto> Services { get; set; } = new();
        public List<BarberCategoryDto> Categories { get; set; } = new();
        public bool HasMoreServices { get; set; }
    }
    public class BarberSessionDto
    {
        public string? VatWarning { get; set; }
        public Guid Id { get; set; }
        public string? CustomerName { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal AmountAfterAllocation { get; set; }
        public decimal PaidAmount { get; set; }
        public List<BarberServiceDto> Items { get; set; } = new();
    }
    public class BarberCategoryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
    }
    public class BarberCatalogDto
    {
        public List<BarberServiceDto> Services { get; set; } = new();
        public bool HasMore { get; set; }
        public int Page { get; set; }
    }
    public class BarberServiceDto
    {
        public decimal? PriceIncludingVat { get; set; }
        public Guid Id { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Amount { get; set; }
    }
}
