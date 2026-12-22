namespace Application.DTOs.Invoices
{
    public class InvoiceListDto
    {
        public Guid Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
        public Guid EmployeeId { get; set; }
        public bool EmployeeIsActive { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
