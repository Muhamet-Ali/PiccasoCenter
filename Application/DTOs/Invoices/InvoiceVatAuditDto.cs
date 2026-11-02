using Domain.Enums;

namespace Application.DTOs.Invoices
{
    public class InvoiceVatAuditDto
    {
        public string Note => "Read-only check of stored VAT arithmetic. Original prices that were never saved cannot be verified. No records are changed.";
        public int CheckedSessions { get; set; }
        public IReadOnlyList<InvoiceVatAuditRowDto> Issues { get; set; } = Array.Empty<InvoiceVatAuditRowDto>();
    }

    public class InvoiceVatAuditRowDto
    {
        public Guid ServiceSessionId { get; set; }
        public string? InvoiceNumber { get; set; }
        public ServiceSessionStatus Status { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<decimal> NetLineAmounts { get; set; } = new();
        public string? Reason { get; set; }
    }
}
