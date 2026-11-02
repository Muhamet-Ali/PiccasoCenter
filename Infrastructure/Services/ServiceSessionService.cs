using Application.DTOs.ServiceSessions;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
namespace Infrastructure.Services
{
    public class ServiceSessionService : IServiceSessionService
    {
        private readonly IServiceSessionRepository _repository;
        private readonly IInvoiceTaxRateService _taxService;
        private readonly TimeProvider _timeProvider;
        public ServiceSessionService(IServiceSessionRepository repository, IInvoiceTaxRateService taxService, TimeProvider? timeProvider = null)
        {
            _repository = repository;
            _taxService = taxService;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }
        public async Task<IReadOnlyList<BarberSessionHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty) return Array.Empty<BarberSessionHistoryDto>();
            return await _repository.GetHistoryAsync(userId, cancellationToken);
        }
        public async Task<BarberDashboardDto?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var dashboard = await _repository.GetDashboardAsync(userId, cancellationToken);
            if (dashboard?.Session != null)
            {
                var session = dashboard.Session;
                session.AllocatedAmount = decimal.Round(session.TotalAmount * 0.05m, 2, MidpointRounding.AwayFromZero);
                session.AmountAfterAllocation = session.TotalAmount - session.AllocatedAmount;
                if (InvoiceTaxRateService.TryRestoreLinePrices(session.Items.Select(item => item.Amount).ToList(), session.TaxRate,
                    session.Subtotal, session.TaxAmount, session.TotalAmount, out var prices, out var ambiguous))
                {
                    for (var index = 0; index < session.Items.Count; index++) session.Items[index].PriceIncludingVat = prices[index];
                }
                else
                {
                    session.VatWarning = ambiguous
                        ? "The original VAT-inclusive line prices cannot be recovered unambiguously from saved data. This bill has not been changed."
                        : "This bill has inconsistent saved VAT amounts. It has not been changed. Please ask the administrator to review it.";
                }
            }
            return dashboard;
        }
        public async Task<BarberCatalogDto> GetCatalogAsync(string? query, Guid? categoryId, int page, CancellationToken cancellationToken = default)
        {
            query = query?.Trim();
            if (query?.Length > 100 || page < 0 || page > 100000)
                throw new ValidationException("Please enter a search of 100 characters or fewer and a valid page.");
            return await _repository.GetCatalogAsync(query, categoryId, page, cancellationToken);
        }
        public async Task ChangeQuantityAsync(Guid userId, Guid sessionId, Guid serviceId, int quantity, int expectedQuantity, CancellationToken cancellationToken = default)
        {
            if (quantity < 0 || quantity > 999 || expectedQuantity < 0 || expectedQuantity > 999)
                throw new ValidationException("Please select a valid quantity between 0 and 999.");
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var session = await _repository.GetOpenTrackedAsync(userId, cancellationToken);
            if (session == null || session.Id != sessionId) throw new ValidationException("This session is no longer open.");
            var item = session.Items.SingleOrDefault(i => i.ServiceId == serviceId);
            var currentQuantity = item?.Quantity ?? 0;
            // Aynı hedef adedi taşıyan tekrar istek hesabı ikinci kez değiştirmez.
            if (currentQuantity == quantity) return;
            if (currentQuantity != expectedQuantity)
                throw new ValidationException("The bill changed in another window. Please review it and try again.");
            var prices = GetSavedPrices(session);
            if (quantity == 0 && item != null)
            {
                session.Items.Remove(item);
                _repository.RemoveItem(item);
            }
            else if (quantity > currentQuantity)
            {
                var service = await _repository.GetServiceAsync(serviceId, cancellationToken);
                if (service == null) throw new ValidationException("Select an available service.");
                if (item == null)
                {
                    item = new ServiceSessionItem { ServiceSession = session, ServiceId = serviceId, Quantity = quantity };
                    session.Items.Add(item);
                    await _repository.AddItemAsync(item, cancellationToken);
                    prices[item.Id] = service.Price * quantity;
                }
                else
                {
                    item.Quantity = quantity;
                    prices[item.Id] += service.Price * (quantity - currentQuantity);
                }
            }
            else if (item != null)
            {
                prices[item.Id] = decimal.Round(prices[item.Id] * quantity / currentQuantity, 2, MidpointRounding.AwayFromZero);
                item.Quantity = quantity;
            }
            Recalculate(session, prices);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        public async Task StartAsync(Guid userId, string? customerName, CancellationToken cancellationToken = default)
        {
            customerName = customerName?.Trim();
            if (customerName?.Length > 200) throw new ValidationException("Customer name must be 200 characters or fewer.");
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var dashboard = await _repository.GetDashboardAsync(userId, cancellationToken);
            if (dashboard == null) throw new ValidationException("Your employee account is unavailable.");
            if (dashboard.Session != null) return;
            var rate = await _taxService.GetCurrentRateAsync(cancellationToken);
            await _repository.AddAsync(new ServiceSession {
                EmployeeId = dashboard.EmployeeId,
                StartedAt = _timeProvider.GetUtcNow().UtcDateTime,
                CustomerName = string.IsNullOrEmpty(customerName) ? null : customerName,
                TaxRate = rate
            }, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        public async Task AddItemAsync(Guid userId, Guid sessionId, Guid serviceId, int quantity, int expectedQuantity, CancellationToken cancellationToken = default)
        {
            if (quantity < 1 || quantity > 999 || expectedQuantity < 0 || expectedQuantity > 999 - quantity)
                throw new ValidationException("Quantity must be between 1 and 999.");
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var session = await _repository.GetOpenTrackedAsync(userId, cancellationToken);
            if (session == null || session.Id != sessionId) throw new ValidationException("This session is no longer open.");
            var service = await _repository.GetServiceAsync(serviceId, cancellationToken);
            if (service == null) throw new ValidationException("Select an available service.");
            var item = session.Items.SingleOrDefault(i => i.ServiceId == serviceId);
            var currentQuantity = item?.Quantity ?? 0;
            if (currentQuantity == expectedQuantity + quantity) return;
            if (currentQuantity != expectedQuantity)
                throw new ValidationException("The bill changed in another window. Please review it and try again.");
            if ((item?.Quantity ?? 0) + quantity > 999) throw new ValidationException("Maximum quantity is 999.");
            var prices = GetSavedPrices(session);
            if (item == null)
            {
                item = new ServiceSessionItem { ServiceSession = session, ServiceId = serviceId, Quantity = quantity };
                session.Items.Add(item);
                await _repository.AddItemAsync(item, cancellationToken);
                prices[item.Id] = service.Price * quantity;
            }
            else
            {
                item.Quantity += quantity;
                prices[item.Id] += service.Price * quantity;
            }
            Recalculate(session, prices);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        public async Task CompleteAsync(Guid userId, Guid sessionId, PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
        {
            if (!Enum.IsDefined(paymentMethod)) throw new ValidationException("Select Cash or Card.");
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var session = await _repository.GetOpenTrackedAsync(userId, cancellationToken);
            if (session == null || session.Id != sessionId)
            {
                if (await _repository.IsCompletedByUserAsync(userId, sessionId, cancellationToken)) return;
                throw new ValidationException("This session is no longer open.");
            }
            if (await _repository.HasInvoiceAsync(sessionId, cancellationToken))
                throw new ValidationException("This session already has an invoice. Please refresh the page.");
            if (session.Items.Count == 0) throw new ValidationException("Add at least one service before finishing.");
            Recalculate(session, GetSavedPrices(session));
            var remaining = session.TotalAmount - session.Payments.Sum(p => p.Amount);
            if (remaining < 0) throw new ValidationException("Payments exceed the session total.");
            var completedAt = _timeProvider.GetUtcNow().UtcDateTime;
            if (remaining > 0)
                await _repository.AddPaymentAsync(new Payment { ServiceSession = session, Amount = remaining, Method = paymentMethod, PaidAt = completedAt }, cancellationToken);
            session.Status = ServiceSessionStatus.Completed;
            session.CompletedAt = completedAt;
            await _repository.AddInvoiceAsync(new Invoice {
                ServiceSession = session,
                IssuedAt = completedAt,
                InvoiceNumber = await _repository.GetNextInvoiceNumberAsync(cancellationToken)
            }, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        public async Task<bool> CancelAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty || sessionId == Guid.Empty) return false;
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var session = await _repository.GetOpenTrackedAsync(userId, cancellationToken);
            if (session == null || session.Id != sessionId || session.Status != ServiceSessionStatus.Open) return false;
            if (await _repository.HasInvoiceAsync(sessionId, cancellationToken))
                throw new ValidationException("Invoiced sessions cannot be cancelled.");
            // Çocuk kayıtlar ve hesap tek transaction'da fiziksel silinir; iptal satırı raporlara kalmaz.
            _repository.RemoveOpenSession(session);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public async Task RemoveItemAsync(Guid userId, Guid sessionId, Guid serviceId, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);
            var session = await _repository.GetOpenTrackedAsync(userId, cancellationToken);
            if (session == null || session.Id != sessionId) throw new ValidationException("This session is no longer open.");
            var prices = GetSavedPrices(session);
            var item = session.Items.SingleOrDefault(i => i.ServiceId == serviceId);
            if (item != null)
            {
                session.Items.Remove(item);
                _repository.RemoveItem(item);
            }
            Recalculate(session, prices);
            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        private static Dictionary<Guid, decimal> GetSavedPrices(ServiceSession session)
        {
            var items = session.Items.ToList();
            if (!InvoiceTaxRateService.TryRestoreLinePrices(items.Select(item => item.Amount).ToList(), session.TaxRate,
                session.Subtotal, session.TaxAmount, session.TotalAmount, out var prices, out var ambiguous))
                throw new ValidationException(ambiguous
                    ? "The saved line prices are ambiguous. Please ask the administrator to review this bill. No changes were saved."
                    : "This bill has inconsistent saved VAT amounts. Please ask the administrator to review it. No changes were saved.");
            return items.Select((item, index) => new { item.Id, Price = prices[index] }).ToDictionary(item => item.Id, item => item.Price);
        }
        private static void Recalculate(ServiceSession session, IReadOnlyDictionary<Guid, decimal> prices)
        {
            decimal total = 0m, tax = 0m, net = 0m;
            foreach (var item in session.Items)
            {
                var line = InvoiceTaxRateService.CalculateLine(prices[item.Id], session.TaxRate);
                item.Amount = line.Subtotal;
                total += line.TotalAmount;
                tax += line.TaxAmount;
                net += line.Subtotal;
            }
            if (total > 9999999999999999.99m) throw new ValidationException("The session total exceeds the supported amount.");
            if (session.Payments.Sum(payment => payment.Amount) > total)
                throw new ValidationException("Payments exceed the session total.");
            session.TotalAmount = total;
            session.TaxAmount = tax;
            session.Subtotal = net;
        }
    }
}
