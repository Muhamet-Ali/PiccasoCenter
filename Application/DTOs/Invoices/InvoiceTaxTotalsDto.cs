namespace Application.DTOs.Invoices
{
    public class InvoiceTaxTotalsDto
    {
        public decimal Subtotal { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
