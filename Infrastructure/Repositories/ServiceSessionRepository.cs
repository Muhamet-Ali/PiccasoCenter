using Application.DTOs.ServiceSessions;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Data.Common;
using System.Globalization;

namespace Infrastructure.Repositories
{
    public class ServiceSessionRepository : IServiceSessionRepository
    {
        private readonly AppDbContext _context;
        public ServiceSessionRepository(AppDbContext context) { _context = context; }

        public async Task<IReadOnlyList<BarberSessionHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking()
                .Where(session => session.Employee.AppUserId == userId && session.Employee.IsActive
                    && session.Status != ServiceSessionStatus.Open)
                .OrderByDescending(session => session.CompletedAt ?? session.StartedAt).ThenByDescending(session => session.Id)
                .Select(session => new BarberSessionHistoryDto
                {
                    Id = session.Id,
                    CustomerName = session.CustomerName,
                    StartedAt = session.StartedAt,
                    Status = session.Status,
                    TotalAmount = session.TotalAmount,
                    InvoiceId = session.Invoice != null ? (Guid?)session.Invoice.Id : null,
                    InvoiceNumber = session.Invoice != null ? session.Invoice.InvoiceNumber : null
                }).ToListAsync(cancellationToken);
        }
        public async Task<BarberDashboardDto?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            await LockSessionWritesAsync(cancellationToken);
            var arabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
            var dashboard = await _context.Employees.AsNoTracking()
                .Where(e => e.AppUserId == userId && e.IsActive)
                .Select(e => new BarberDashboardDto { EmployeeId = e.Id, EmployeeName = e.Name }).SingleOrDefaultAsync(cancellationToken);
            if (dashboard == null) return null;
            dashboard.Session = await _context.ServiceSessions.AsNoTracking()
                .Where(s => s.EmployeeId == dashboard.EmployeeId && s.Status == ServiceSessionStatus.Open)
                .OrderBy(s => s.StartedAt).ThenBy(s => s.Id)
                .Select(s => new BarberSessionDto {
                    Id = s.Id, CustomerName = s.CustomerName, TaxRate = s.TaxRate, Subtotal = s.Subtotal, TaxAmount = s.TaxAmount, TotalAmount = s.TotalAmount,
                    PaidAmount = s.Payments.Sum(p => p.Amount),
                    Items = s.Items.OrderBy(i => i.Service.NameEn).Select(i => new BarberServiceDto {
                        Id = i.ServiceId, Name = arabic && i.Service.NameAr != "" ? i.Service.NameAr : i.Service.NameEn, Quantity = i.Quantity, Amount = i.Amount
                    }).ToList()
                }).FirstOrDefaultAsync(cancellationToken);
            if (dashboard.Session != null)
            {
                dashboard.Categories = await _context.ServiceCategories.AsNoTracking()
                    .Where(category => category.IsActive && category.Services.Any(service => service.IsActive))
                    .OrderBy(category => arabic && category.NameAr != "" ? category.NameAr : category.NameEn).ThenBy(category => category.Id)
                    .Select(category => new BarberCategoryDto { Id = category.Id, Name = arabic && category.NameAr != "" ? category.NameAr : category.NameEn })
                    .ToListAsync(cancellationToken);
                var catalog = await GetCatalogAsync(null, null, 0, cancellationToken);
                dashboard.Services = catalog.Services;
                dashboard.HasMoreServices = catalog.HasMore;
            }
            return dashboard;
        }

        private IQueryable<BarberServiceDto> CatalogQuery(string? query, Guid? categoryId)
        {
            var arabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
            return _context.Services.AsNoTracking()
                .Where(service => service.IsActive && service.ServiceCategory.IsActive
                    && (!categoryId.HasValue || service.ServiceCategoryId == categoryId.Value)
                    && (string.IsNullOrEmpty(query) || service.NameEn.Contains(query)
                        || service.NameAr.Contains(query) || service.ServiceCategory.NameEn.Contains(query) || service.ServiceCategory.NameAr.Contains(query)))
                .OrderBy(service => arabic && service.NameAr != "" ? service.NameAr : service.NameEn).ThenBy(service => service.Id)
                .Select(service => new BarberServiceDto
                {
                    Id = service.Id, Name = arabic && service.NameAr != "" ? service.NameAr : service.NameEn, Amount = service.Price,
                    CategoryId = service.ServiceCategoryId, CategoryName = arabic && service.ServiceCategory.NameAr != "" ? service.ServiceCategory.NameAr : service.ServiceCategory.NameEn
                });
        }
        public async Task<BarberCatalogDto> GetCatalogAsync(string? query, Guid? categoryId, int page, CancellationToken cancellationToken = default)
        {
            const int pageSize = 20;
            var services = await CatalogQuery(query, categoryId).Skip(page * pageSize).Take(pageSize + 1).ToListAsync(cancellationToken);
            var hasMore = services.Count > pageSize;
            if (hasMore) services.RemoveAt(pageSize);
            return new BarberCatalogDto { Services = services, HasMore = hasMore, Page = page };
        }
        public async Task<ServiceSession?> GetOpenTrackedAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            await LockSessionWritesAsync(cancellationToken);
            return await _context.ServiceSessions.Include(s => s.Items).Include(s => s.Payments)
                .Where(s => s.Employee.AppUserId == userId && s.Employee.IsActive && s.Status == ServiceSessionStatus.Open)
                .OrderBy(s => s.StartedAt).ThenBy(s => s.Id).FirstOrDefaultAsync(cancellationToken);
        }
        public async Task<Service?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.IsActive && s.ServiceCategory.IsActive, cancellationToken);
        }
        public async Task<DbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            return new RepositoryTransaction(transaction);
        }
        private async Task LockSessionWritesAsync(CancellationToken cancellationToken)
        {
            if (_context.Database.CurrentTransaction == null) return;
            await using var command = _context.Database.GetDbConnection().CreateCommand();
            command.Transaction = _context.Database.CurrentTransaction.GetDbTransaction();
            command.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = @resource,
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                SELECT @result;
                """;
            var resource = command.CreateParameter();
            resource.ParameterName = "@resource";
            // Tek salonun hesap yazmaları ortak sıraya alınır; farklı berberlerin serializable aralık kilitleri de yarışmaz.
            resource.Value = "Picasso.ServiceSessions.Write";
            command.Parameters.Add(resource);
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) < 0)
                throw new System.ComponentModel.DataAnnotations.ValidationException("The bill is being updated. Please try again.");
        }
        public async Task<bool> IsCompletedByUserAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessions.AsNoTracking().AnyAsync(session => session.Id == sessionId
                && session.Employee.AppUserId == userId && session.Status == ServiceSessionStatus.Completed
                && session.Invoice != null, cancellationToken);
        }

        public async Task AddAsync(ServiceSession session, CancellationToken cancellationToken = default)
        {
            await _context.ServiceSessions.AddAsync(session, cancellationToken);
        }
        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        public async Task<bool> HasInvoiceAsync(Guid sessionId, CancellationToken cancellationToken = default)
        {
            return await _context.Invoices.AsNoTracking()
                .AnyAsync(invoice => invoice.ServiceSessionId == sessionId, cancellationToken);
        }
        public void RemoveOpenSession(ServiceSession session)
        {
            _context.Payments.RemoveRange(session.Payments);
            _context.ServiceSessionItems.RemoveRange(session.Items);
            _context.ServiceSessions.Remove(session);
        }
        public void RemoveItem(ServiceSessionItem item) { _context.ServiceSessionItems.Remove(item); }
        public async Task AddItemAsync(ServiceSessionItem item, CancellationToken cancellationToken = default)
        {
            await _context.ServiceSessionItems.AddAsync(item, cancellationToken);
        }
        public async Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default)
        {
            await _context.Payments.AddAsync(payment, cancellationToken);
        }
        public async Task AddInvoiceAsync(Invoice invoice, CancellationToken cancellationToken = default)
        {
            await _context.Invoices.AddAsync(invoice, cancellationToken);
        }
        public async Task<string> GetNextInvoiceNumberAsync(CancellationToken cancellationToken = default)
        {
            var transaction = _context.Database.CurrentTransaction
                ?? throw new InvalidOperationException("Invoice numbering requires an active transaction.");
            await using var command = _context.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            // Kilit commit'e kadar tutulur; eşzamanlı faturalar aynı sıra numarasını alamaz.
            command.CommandText = """
                DECLARE @lockResult int;
                EXEC @lockResult = sys.sp_getapplock @Resource = N'Picasso.InvoiceNumber',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                IF @lockResult < 0 THROW 50001, 'Invoice number could not be reserved.', 1;
                SELECT COALESCE(MAX(TRY_CONVERT(bigint, SUBSTRING(InvoiceNumber, 5, 46))), 0)
                FROM Invoices
                WHERE InvoiceNumber LIKE N'INV-%'
                  AND SUBSTRING(InvoiceNumber, 5, 46) NOT LIKE N'%[^0-9]%';
                """;
            var last = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            return "INV-" + checked(last + 1).ToString("D6", CultureInfo.InvariantCulture);
        }
    }
}
