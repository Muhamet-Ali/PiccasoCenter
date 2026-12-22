using Domain.Enums;

namespace Application.DTOs.Invoices
{
    public class InvoiceDetailDto
    {
        public string? VatWarning { get; set; }
        public Guid Id { get; set; }
        public Guid ServiceSessionId { get; set; }
        public bool EmployeeIsActive { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public ServiceSessionStatus Status { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal AmountAfterAllocation { get; set; }
        public IReadOnlyList<InvoiceItemDto> Items { get; set; } = Array.Empty<InvoiceItemDto>();
        public IReadOnlyList<InvoicePaymentDto> Payments { get; set; } = Array.Empty<InvoicePaymentDto>();
    }

    public class InvoiceItemDto
    {
        public bool IsActive { get; set; }
        public decimal? PriceIncludingVat { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Amount { get; set; }
    }

    public class InvoicePaymentDto
    {
        public PaymentMethod Method { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaidAt { get; set; }
    }
}
