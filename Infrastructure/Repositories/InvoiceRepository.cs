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

        public async Task<IReadOnlyList<InvoiceVatAuditRowDto>> GetVatAuditRowsAsync(CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking()
                .OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id)
                .Select(session => new InvoiceVatAuditRowDto
                {
                    ServiceSessionId = session.Id,
                    InvoiceNumber = session.Invoice != null ? session.Invoice.InvoiceNumber : null,
                    Status = session.Status,
                    Subtotal = session.Subtotal,
                    TaxRate = session.TaxRate,
                    TaxAmount = session.TaxAmount,
                    TotalAmount = session.TotalAmount,
                    NetLineAmounts = session.Items.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
                        .Select(item => item.Amount).ToList()
                }).ToListAsync(cancellationToken);
        }

        public async Task<InvoiceDetailDto?> GetByIdAsync(Guid id, Guid? employeeUserId, CancellationToken cancellationToken = default)
        {
            return await InvoiceDetailsQuery(employeeUserId).SingleOrDefaultAsync(invoice => invoice.Id == id, cancellationToken);
        }

        public async Task<InvoiceDetailDto?> GetCompletedBySessionIdAsync(Guid serviceSessionId, Guid? employeeUserId, CancellationToken cancellationToken = default)
        {
            return await InvoiceDetailsQuery(employeeUserId)
                .SingleOrDefaultAsync(invoice => invoice.ServiceSessionId == serviceSessionId && invoice.Status == ServiceSessionStatus.Completed, cancellationToken);
        }

        private IQueryable<InvoiceDetailDto> InvoiceDetailsQuery(Guid? employeeUserId)
        {
            return _context.Invoices.AsNoTracking()
                .Where(invoice => !employeeUserId.HasValue || invoice.ServiceSession.Employee.AppUserId == employeeUserId.Value)
                .Select(invoice => new InvoiceDetailDto
                {
                    Id = invoice.Id,
                    ServiceSessionId = invoice.ServiceSessionId,
                    EmployeeIsActive = invoice.ServiceSession.Employee.IsActive,
                    InvoiceNumber = invoice.InvoiceNumber,
                    IssuedAt = invoice.IssuedAt,
                    EmployeeName = invoice.ServiceSession.Employee.Name,
                    CustomerName = invoice.ServiceSession.CustomerName,
                    Status = invoice.ServiceSession.Status,
                    Subtotal = invoice.ServiceSession.Subtotal,
                    TaxRate = invoice.ServiceSession.TaxRate,
                    TaxAmount = invoice.ServiceSession.TaxAmount,
                    TotalAmount = invoice.ServiceSession.TotalAmount,
                    Items = invoice.ServiceSession.Items.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
                        .Select(item => new InvoiceItemDto
                        {
                            NameEn = item.Service.NameEn,
                            NameAr = item.Service.NameAr,
                            IsActive = item.Service.IsActive && item.Service.ServiceCategory.IsActive,
                            Quantity = item.Quantity,
                            Amount = item.Amount
                        }).ToList(),
                    Payments = invoice.ServiceSession.Payments.OrderBy(payment => payment.PaidAt).ThenBy(payment => payment.Id)
                        .Select(payment => new InvoicePaymentDto
                        {
                            Method = payment.Method,
                            Amount = payment.Amount,
                            PaidAt = payment.PaidAt
                        }).ToList()
                });
        }

        public async Task<IReadOnlyList<InvoiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Invoices.AsNoTracking()
                .OrderByDescending(invoice => invoice.IssuedAt)
                .ThenByDescending(invoice => invoice.CreatedAt)
                .ThenByDescending(invoice => invoice.Id)
                .Select(invoice => new InvoiceListDto
                {
                    Id = invoice.Id,
                    EmployeeId = invoice.ServiceSession.EmployeeId,
                    EmployeeIsActive = invoice.ServiceSession.Employee.IsActive,
                    InvoiceNumber = invoice.InvoiceNumber,
                    IssuedAt = invoice.IssuedAt,
                    EmployeeName = invoice.ServiceSession.Employee.Name,
                    CustomerName = invoice.ServiceSession.CustomerName,
                    Subtotal = invoice.ServiceSession.Subtotal,
                    TaxAmount = invoice.ServiceSession.TaxAmount,
                    TotalAmount = invoice.ServiceSession.TotalAmount
                }).ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<TopEmployeeDto>> GetTopEmployeesAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken = default)
        {
            return await _context.Invoices
                .AsNoTracking()
                .Where(invoice => invoice.ServiceSession.Employee.IsActive && invoice.ServiceSession.Status == ServiceSessionStatus.Completed
                    && invoice.ServiceSession.CompletedAt >= startsAt && invoice.ServiceSession.CompletedAt < endsAt)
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
                    Id = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    IssuedAt = invoice.IssuedAt,
                    EmployeeName = invoice.ServiceSession.Employee.IsActive ? invoice.ServiceSession.Employee.Name : "—",
                    Subtotal = invoice.ServiceSession.Subtotal,
                    TaxAmount = invoice.ServiceSession.TaxAmount,
                    TotalAmount = invoice.ServiceSession.TotalAmount
                })
                .ToListAsync(cancellationToken);
        }
    }
}

