using Application.DTOs.Reports;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Services
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _reportRepository;
        private readonly TimeProvider _timeProvider;

        public ReportService(IReportRepository reportRepository, TimeProvider timeProvider)
        {
            _reportRepository = reportRepository;
            _timeProvider = timeProvider;
        }

        public async Task<decimal> GetTotalTaxAsync(CancellationToken cancellationToken = default)
        {
            return await _reportRepository.GetTotalTaxAsync(_timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        public async Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeRevenueAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _reportRepository.GetEmployeeRevenueAsync(startsAtUtc, endsAtUtc, cancellationToken);
        }

        public async Task<RevenueTrendDto> GetRevenueTrendAsync(CancellationToken cancellationToken = default)
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var today = nowUtc.AddHours(4).Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            // Son 30 gün ile ayın başı birlikte kapsanır; bugün ve ay toplamı aynı satırlardan hesaplanır.
            var firstDay = today.AddDays(-29) < monthStart ? today.AddDays(-29) : monthStart;
            var rows = await _reportRepository.GetDailyRevenueAsync(
                DateTime.SpecifyKind(firstDay.AddHours(-4), DateTimeKind.Utc), nowUtc, cancellationToken);
            var byDate = rows.ToDictionary(row => row.Date.Date);
            var days = new List<DailyRevenueDto>();
            for (var day = today.AddDays(-29); day <= today; day = day.AddDays(1))
                days.Add(byDate.TryGetValue(day, out var row) ? row : new DailyRevenueDto { Date = day });

            return new RevenueTrendDto
            {
                TodayLocal = today,
                TodayRevenue = byDate.TryGetValue(today, out var todayRow) ? todayRow.GrossRevenue : 0m,
                MonthRevenue = rows.Where(row => row.Date >= monthStart).Sum(row => row.GrossRevenue),
                Days = days
            };
        }

        public async Task<ReportOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var trend = await GetRevenueTrendAsync(cancellationToken);
            var startUtc = DateTime.SpecifyKind(trend.TodayLocal.AddDays(-29).AddHours(-4), DateTimeKind.Utc);
            var employees = await _reportRepository.GetEmployeeRevenueAsync(startUtc, nowUtc, cancellationToken);
            var weekdays = new int[7];
            foreach (var day in trend.Days)
                weekdays[(int)day.Date.DayOfWeek] += day.InvoiceCount;

            return new ReportOverviewDto
            {
                Totals = await _reportRepository.GetTotalsAsync(nowUtc, cancellationToken),
                Trend = trend,
                WeekdayInvoiceCounts = weekdays,
                Categories = await _reportRepository.GetCategoryRevenueAsync(startUtc, nowUtc, cancellationToken),
                Employees = employees,
                TopServices = await _reportRepository.GetTopServicesAsync(startUtc, nowUtc, cancellationToken)
            };
        }

        public async Task<ReportDto> GetReportAsync(ReportRequestDto request, CancellationToken cancellationToken = default)
        {
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var nowLocal = DateTime.SpecifyKind(nowUtc.AddHours(4), DateTimeKind.Unspecified);
            var date = request.Date ?? DateOnly.FromDateTime(nowLocal);
            var year = request.Year ?? nowLocal.Year;
            var month = request.Month ?? nowLocal.Month;
            var start = request.Type switch
            {
                ReportType.Daily => date.ToDateTime(TimeOnly.MinValue),
                ReportType.Monthly => new DateTime(year, month, 1),
                _ => new DateTime(year, 1, 1)
            };
            if (start.Year < 1900 || start.Year > 9998)
                throw new ValidationException("Please select a year between 1900 and 9998.");
            if (start > nowLocal)
                throw new ValidationException("Future periods are not available. Please select a current or past period.");

            var periodEnd = request.Type switch
            {
                ReportType.Daily => start.AddDays(1),
                ReportType.Monthly => start.AddMonths(1),
                _ => start.AddYears(1)
            };
            var end = periodEnd > nowLocal ? nowLocal : periodEnd;
            var startUtc = DateTime.SpecifyKind(start.AddHours(-4), DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(end.AddHours(-4), DateTimeKind.Utc);
            // Alt raporlar hesap tamamlama/silme işlemleri arasında farklı veri kümeleri görmez.
            await using var transaction = await _reportRepository.BeginReadTransactionAsync(cancellationToken);
            var revenue = await _reportRepository.GetRevenueAsync(request.Type, startUtc, endUtc, cancellationToken);
            var payments = await _reportRepository.GetPaymentsAsync(request.Type, startUtc, endUtc, nowUtc, cancellationToken);
            var employees = await _reportRepository.GetEmployeeRevenueAsync(startUtc, endUtc, cancellationToken);
            var quantities = await _reportRepository.GetEmployeeQuantitiesAsync(startUtc, endUtc, cancellationToken);
            var quantityByEmployee = quantities.ToDictionary(item => item.EmployeeId, item => item.TotalQuantity);
            foreach (var employee in employees)
                employee.TotalQuantity = quantityByEmployee.GetValueOrDefault(employee.EmployeeId);
            var mostQuantity = employees.Select(item => item.TotalQuantity).DefaultIfEmpty(0).Max();
            var topServices = await _reportRepository.GetTopServicesAsync(startUtc, endUtc, cancellationToken);
            var busyHours = await _reportRepository.GetBusyHoursAsync(startUtc, endUtc, nowUtc, cancellationToken);
            var revenueByBucket = revenue.ToDictionary(item => item.Bucket);
            var paymentsByBucket = payments.ToDictionary(item => item.Bucket);
            var buckets = new List<ReportBucketDto>();
            var cursor = start;
            // Yalnız başlamış dilimler oluşturulur; gelecek saat/gün/aylar sıfırla doldurulmaz.
            while (cursor < end)
            {
                var key = request.Type == ReportType.Daily ? cursor.Hour
                    : request.Type == ReportType.Monthly ? cursor.Day : cursor.Month;
                revenueByBucket.TryGetValue(key, out var income);
                paymentsByBucket.TryGetValue(key, out var collected);
                buckets.Add(new ReportBucketDto
                {
                    Bucket = key,
                    NetRevenue = income?.NetRevenue ?? 0m,
                    Tax = income?.Tax ?? 0m,
                    GrossRevenue = income?.GrossRevenue ?? 0m,
                    InvoiceCount = income?.InvoiceCount ?? 0,
                    Cash = collected?.Cash ?? 0m,
                    Card = collected?.Card ?? 0m
                });
                cursor = request.Type switch
                {
                    ReportType.Daily => cursor.AddHours(1),
                    ReportType.Monthly => cursor.AddDays(1),
                    _ => cursor.AddMonths(1)
                };
            }

            var collectedAmount = buckets.Sum(item => item.Cash + item.Card);
            // İşletme içi ayırma tahsilata uygulanır; kayıtlı KDV ve fiyat hesaplarına katılmaz.
            var allocatedAmount = decimal.Round(collectedAmount * 0.05m, 2, MidpointRounding.AwayFromZero);
            return new ReportDto
            {
                Request = new ReportRequestDto { Type = request.Type, Date = date, Month = month, Year = year },
                StartsAtLocal = start,
                EndsAtLocal = end,
                IsPartial = end < periodEnd,
                CollectedAmount = collectedAmount,
                AllocatedAmount = allocatedAmount,
                AmountAfterAllocation = collectedAmount - allocatedAmount,
                Buckets = buckets,
                Employees = employees,
                MostServicesEmployees = employees.Where(item => mostQuantity > 0 && item.TotalQuantity == mostQuantity).ToList(),
                TopServices = topServices,
                BusyHours = busyHours,
                Totals = new ReportBucketDto
                {
                    NetRevenue = buckets.Sum(item => item.NetRevenue),
                    Tax = buckets.Sum(item => item.Tax),
                    GrossRevenue = buckets.Sum(item => item.GrossRevenue),
                    InvoiceCount = buckets.Sum(item => item.InvoiceCount),
                    Cash = buckets.Sum(item => item.Cash),
                    Card = buckets.Sum(item => item.Card)
                }
            };
        }
    }
}
