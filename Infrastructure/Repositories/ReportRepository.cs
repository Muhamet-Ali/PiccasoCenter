using Application.DTOs.Reports;
using Application.Interfaces.Repositories;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly AppDbContext _context;

        public ReportRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<decimal> GetTotalTaxAsync(DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking()
                .Where(session => session.Status == ServiceSessionStatus.Completed && session.CompletedAt < endsAtUtc)
                .SumAsync(session => (decimal?)session.TaxAmount, cancellationToken) ?? 0m;
        }

        public async Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeRevenueAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            // Fatura ve ciro hizmet satırlarına join edilmez; her hesap bir kez sayılır.
            return await _context.ServiceSessions.AsNoTracking()
                .Where(session => session.Status == ServiceSessionStatus.Completed
                    && session.CompletedAt >= startsAtUtc && session.CompletedAt < endsAtUtc)
                .GroupBy(session => new { session.EmployeeId, session.Employee.Name })
                .OrderByDescending(group => group.Sum(session => session.Subtotal))
                .ThenBy(group => group.Key.Name)
                .ThenBy(group => group.Key.EmployeeId)
                .Select(group => new EmployeePerformanceDto
                {
                    EmployeeId = group.Key.EmployeeId,
                    EmployeeName = group.Key.Name,
                    NetRevenue = group.Sum(session => session.Subtotal),
                    InvoiceCount = group.Count(session => session.Invoice != null),
                    AverageInvoiceAmount = group.Average(session => session.Invoice != null ? (decimal?)session.TotalAmount : null) ?? 0m
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeQuantitiesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessionItems.AsNoTracking()
                .Where(item => item.ServiceSession.Status == ServiceSessionStatus.Completed
                    && item.ServiceSession.CompletedAt >= startsAtUtc && item.ServiceSession.CompletedAt < endsAtUtc)
                .GroupBy(item => item.ServiceSession.EmployeeId)
                .Select(group => new EmployeePerformanceDto
                {
                    EmployeeId = group.Key,
                    TotalQuantity = group.Sum(item => item.Quantity)
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ServiceAnalysisDto>> GetTopServicesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessionItems.AsNoTracking()
                .Where(item => item.ServiceSession.Status == ServiceSessionStatus.Completed
                    && item.ServiceSession.CompletedAt >= startsAtUtc && item.ServiceSession.CompletedAt < endsAtUtc)
                .GroupBy(item => new { item.ServiceId, item.Service.NameEn })
                .OrderByDescending(group => group.Sum(item => item.Quantity))
                .ThenByDescending(group => group.Sum(item => item.Amount))
                .ThenBy(group => group.Key.ServiceId)
                .Take(5)
                .Select(group => new ServiceAnalysisDto
                {
                    ServiceId = group.Key.ServiceId,
                    ServiceName = group.Key.NameEn,
                    Quantity = group.Sum(item => item.Quantity),
                    NetRevenue = group.Sum(item => item.Amount)
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<BusyHourDto>> GetBusyHoursAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking()
                .Where(session => session.Status == ServiceSessionStatus.Completed && session.CompletedAt < endsAtUtc
                    && session.StartedAt >= startsAtUtc && session.StartedAt < endsAtUtc)
                .GroupBy(session => session.StartedAt.AddHours(4).Hour)
                .OrderBy(group => group.Key)
                .Select(group => new BusyHourDto
                {
                    Hour = group.Key,
                    TransactionCount = group.Count()
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ReportBucketDto>> GetRevenueAsync(ReportType type, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            // Abu Dabi UTC+4: aralık UTC ile filtrelenir, gruplama yerel saate göre yapılır.
            return await _context.ServiceSessions.AsNoTracking()
                .Where(session => session.Status == ServiceSessionStatus.Completed
                    && session.CompletedAt >= startsAtUtc && session.CompletedAt < endsAtUtc)
                .GroupBy(session => type == ReportType.Daily ? session.CompletedAt!.Value.AddHours(4).Hour
                    : type == ReportType.Monthly ? session.CompletedAt!.Value.AddHours(4).Day
                    : session.CompletedAt!.Value.AddHours(4).Month)
                .OrderBy(group => group.Key)
                .Select(group => new ReportBucketDto
                {
                    Bucket = group.Key,
                    NetRevenue = group.Sum(session => session.Subtotal),
                    Tax = group.Sum(session => session.TaxAmount),
                    GrossRevenue = group.Sum(session => session.TotalAmount),
                    InvoiceCount = group.Count(session => session.Invoice != null)
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ReportBucketDto>> GetPaymentsAsync(ReportType type, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            // Ödemeler ayrı toplanır; nakit/kart bölünmesi ciroyu çoğaltmaz.
            return await _context.Payments.AsNoTracking()
                .Where(payment => payment.ServiceSession.Status == ServiceSessionStatus.Completed
                    && payment.ServiceSession.CompletedAt < endsAtUtc
                    && payment.PaidAt >= startsAtUtc && payment.PaidAt < endsAtUtc)
                .GroupBy(payment => type == ReportType.Daily ? payment.PaidAt.AddHours(4).Hour
                    : type == ReportType.Monthly ? payment.PaidAt.AddHours(4).Day
                    : payment.PaidAt.AddHours(4).Month)
                .OrderBy(group => group.Key)
                .Select(group => new ReportBucketDto
                {
                    Bucket = group.Key,
                    Cash = group.Sum(payment => payment.Method == PaymentMethod.Cash ? payment.Amount : 0m),
                    Card = group.Sum(payment => payment.Method == PaymentMethod.Card ? payment.Amount : 0m)
                })
                .ToListAsync(cancellationToken);
        }
    }
}
