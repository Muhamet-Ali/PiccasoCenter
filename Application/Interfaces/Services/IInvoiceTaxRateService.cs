using Application.DTOs.Invoices;

namespace Application.Interfaces.Services
{
    public interface IInvoiceTaxRateService
    {
        Task<decimal> GetCurrentRateAsync(CancellationToken cancellationToken = default);
        Task UpdateAsync(TaxRateEditDto dto, CancellationToken cancellationToken = default);
        Task<InvoiceTaxTotalsDto> CalculateAsync(decimal totalAmount, CancellationToken cancellationToken = default);
    }
}
