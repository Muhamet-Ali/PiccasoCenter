using Application.DTOs.Invoices;
using Application.Interfaces.Repositories;
using Infrastructure.Data;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly AppDbContext _context;

        public InvoiceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default)
        {
            return await _context.Invoices
                .AsNoTracking()
                .Where(invoice => invoice.ServiceSession.Status == ServiceSessionStatus.Completed
                    && invoice.IssuedAt >= startsAt && invoice.IssuedAt < endsAt)
                .GroupBy(invoice => new { invoice.ServiceSession.EmployeeId, invoice.ServiceSession.Employee.Name })
                .OrderByDescending(group => group.Count())
                .ThenByDescending(group => group.Sum(invoice => invoice.ServiceSession.Subtotal))
                .ThenBy(group => group.Key.EmployeeId)
                .Take(5)
                .Select(group => new TopEmployeeDto
                {
                    EmployeeName = group.Key.Name,
                    Revenue = group.Sum(invoice => invoice.ServiceSession.Subtotal),
                    InvoiceCount = group.Count()
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            var summary = await _context.ServiceSessions
                .AsNoTracking()
                .Where(session => session.Status == ServiceSessionStatus.Completed)
                .GroupBy(session => 1)
                .Select(group => new DashboardSummaryDto
                {
                    GrossRevenue = group.Sum(session => session.TotalAmount),
                    TotalTax = group.Sum(session => session.TaxAmount),
                    EmployeeRevenue = group.Sum(session => session.Subtotal),
                    InvoiceCount = group.Count(session => session.Invoice != null)
                })
                .SingleOrDefaultAsync(cancellationToken);

            return summary ?? new DashboardSummaryDto();
        }
        public async Task<IReadOnlyList<LatestInvoiceDto>> GetLatestFiveAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Invoices
                .AsNoTracking()
                .OrderByDescending(invoice => invoice.IssuedAt)
                .ThenByDescending(invoice => invoice.CreatedAt)
                .ThenByDescending(invoice => invoice.Id)
                .Take(5)
                .Select(invoice => new LatestInvoiceDto
                {
                    InvoiceNumber = invoice.InvoiceNumber,
                    IssuedAt = invoice.IssuedAt,
                    EmployeeName = invoice.ServiceSession.Employee.Name,
                    Subtotal = invoice.ServiceSession.Subtotal,
                    TaxAmount = invoice.ServiceSession.TaxAmount,
                    TotalAmount = invoice.ServiceSession.TotalAmount
                })
                .ToListAsync(cancellationToken);
        }
    }
}

