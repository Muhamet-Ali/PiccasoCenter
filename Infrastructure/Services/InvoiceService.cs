using Application.DTOs.Invoices;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;

namespace Infrastructure.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IInvoiceRepository _invoiceRepository;

        public InvoiceService(IInvoiceRepository invoiceRepository)
        {
            _invoiceRepository = invoiceRepository;
        }

        public async Task<InvoiceVatAuditDto> GetVatAuditAsync(CancellationToken cancellationToken = default)
        {
            var rows = await _invoiceRepository.GetVatAuditRowsAsync(cancellationToken);
            var issues = new List<InvoiceVatAuditRowDto>();
            foreach (var row in rows)
            {
                if (InvoiceTaxRateService.TryRestoreLinePrices(row.NetLineAmounts, row.TaxRate, row.Subtotal,
                    row.TaxAmount, row.TotalAmount, out _, out var ambiguous)) continue;
                row.Reason = ambiguous ? "Original VAT-inclusive line prices are ambiguous."
                    : "Saved line amounts, VAT and invoice totals are inconsistent.";
                issues.Add(row);
            }
            return new InvoiceVatAuditDto { CheckedSessions = rows.Count, Issues = issues };
        }

        public async Task<IReadOnlyList<InvoiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _invoiceRepository.GetAllAsync(cancellationToken);
        }

        public async Task<InvoiceDetailDto?> GetByIdAsync(Guid id, Guid? employeeUserId, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty || employeeUserId == Guid.Empty)
                return null;
            var invoice = await _invoiceRepository.GetByIdAsync(id, employeeUserId, cancellationToken);
            SetLinePrices(invoice);
            return invoice;
        }

        public async Task<InvoiceDetailDto?> GetCompletedBySessionIdAsync(Guid serviceSessionId, Guid? employeeUserId, CancellationToken cancellationToken = default)
        {
            if (serviceSessionId == Guid.Empty || employeeUserId == Guid.Empty)
                return null;
            var invoice = await _invoiceRepository.GetCompletedBySessionIdAsync(serviceSessionId, employeeUserId, cancellationToken);
            SetLinePrices(invoice);
            return invoice;
        }

        private static void SetLinePrices(InvoiceDetailDto? invoice)
        {
            if (invoice == null) return;
            invoice.AllocatedAmount = decimal.Round(invoice.TotalAmount * 0.05m, 2, MidpointRounding.AwayFromZero);
            invoice.AmountAfterAllocation = invoice.TotalAmount - invoice.AllocatedAmount;
            if (!InvoiceTaxRateService.TryRestoreLinePrices(invoice.Items.Select(item => item.Amount).ToList(), invoice.TaxRate,
                invoice.Subtotal, invoice.TaxAmount, invoice.TotalAmount, out var prices, out var ambiguous))
            {
                invoice.VatWarning = ambiguous
                    ? "The original VAT-inclusive line prices cannot be recovered unambiguously from saved data. Saved totals have not been changed."
                    : "This invoice has inconsistent saved VAT amounts. Saved totals have not been changed. Please request an administrator review.";
                return;
            }
            for (var index = 0; index < invoice.Items.Count; index++) invoice.Items[index].PriceIncludingVat = prices[index];
        }

        public async Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default)
        {
            return await _invoiceRepository.GetTopEmployeesAsync(startsAt, endsAt, cancellationToken);
        }

        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            return await _invoiceRepository.GetDashboardSummaryAsync(cancellationToken);
        }
        public async Task<IReadOnlyList<LatestInvoiceDto>> GetLatestFiveAsync(CancellationToken cancellationToken = default)
        {
            return await _invoiceRepository.GetLatestFiveAsync(cancellationToken);
        }
    }
}

