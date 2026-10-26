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

