using Application.DTOs.Invoices;
using Application.Interfaces.Services;
using Microsoft.Extensions.Hosting;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Infrastructure.Services
{
    public class InvoiceTaxRateService : IInvoiceTaxRateService
    {
        private readonly string _settingsPath;
        private readonly SemaphoreSlim _settingsLock = new SemaphoreSlim(1, 1);

        public InvoiceTaxRateService(IHostEnvironment environment)
        {
            _settingsPath = Path.Combine(environment.ContentRootPath, "App_Data", "invoice-tax.json");
        }

        public async Task<decimal> GetCurrentRateAsync(CancellationToken cancellationToken = default)
        {
            await _settingsLock.WaitAsync(cancellationToken);
            try
            {
                if (!File.Exists(_settingsPath))
                    return 5m;
                await using var stream = new FileStream(_settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                var settings = await JsonSerializer.DeserializeAsync<TaxRateEditDto>(stream, cancellationToken: cancellationToken);
                if (settings == null)
                    throw new ValidationException("The VAT settings could not be read.");
                Validate(settings);
                return settings.TaxRate!.Value;
            }
            finally { _settingsLock.Release(); }
        }

        public async Task UpdateAsync(TaxRateEditDto dto, CancellationToken cancellationToken = default)
        {
            Validate(dto);
            await _settingsLock.WaitAsync(cancellationToken);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
                var temporaryPath = _settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
                    {
                        await JsonSerializer.SerializeAsync(stream, dto, cancellationToken: cancellationToken);
                        await stream.FlushAsync(cancellationToken);
                    }
                    cancellationToken.ThrowIfCancellationRequested();
                    // Dosya tek adımda değiştirilir; yarım yazılmış ayar okunmaz.
                    File.Move(temporaryPath, _settingsPath, overwrite: true);
                }
                finally
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
            }
            finally { _settingsLock.Release(); }
        }

        public async Task<InvoiceTaxTotalsDto> CalculateAsync(decimal totalAmount, CancellationToken cancellationToken = default)
        {
            if (totalAmount < 0m || totalAmount > 9999999999999999.99m || totalAmount != decimal.Round(totalAmount, 2))
                throw new ValidationException("The VAT-inclusive total must be non-negative and have at most two decimal places.");
            var rate = await GetCurrentRateAsync(cancellationToken);
            return CalculateLine(totalAmount, rate);
        }

        public static InvoiceTaxTotalsDto CalculateLine(decimal totalAmount, decimal taxRate)
        {
            if (totalAmount < 0m || totalAmount > 9999999999999999.99m || decimal.Round(totalAmount, 2) != totalAmount
                || taxRate < 0m || taxRate > 100m)
                throw new ValidationException("Enter a valid VAT-inclusive amount and VAT rate.");
            var tax = decimal.Round(totalAmount * taxRate / (100m + taxRate), 2, MidpointRounding.AwayFromZero);
            return new InvoiceTaxTotalsDto
            {
                Subtotal = totalAmount - tax,
                TaxRate = taxRate,
                TaxAmount = tax,
                TotalAmount = totalAmount
            };
        }

        public static bool TryRestoreLinePrices(IReadOnlyList<decimal> netAmounts, decimal taxRate, decimal subtotal,
            decimal taxAmount, decimal totalAmount, out List<decimal> prices, out bool ambiguous)
        {
            prices = new List<decimal>();
            ambiguous = false;
            if (taxRate < 0m || taxRate > 100m || subtotal < 0m || taxAmount < 0m || totalAmount < 0m
                || totalAmount > 9999999999999999.99m || netAmounts.Any(amount => amount < 0m || decimal.Round(amount, 2) != amount)
                || netAmounts.Sum() != subtotal || subtotal + taxAmount != totalAmount)
                return false;
            var maximums = new List<decimal>();
            foreach (var net in netAmounts)
            {
                var center = decimal.Round(net * (100m + taxRate) / 100m, 2, MidpointRounding.AwayFromZero);
                var candidates = new List<decimal>();
                for (var cents = -2; cents <= 2; cents++)
                {
                    var gross = center + cents / 100m;
                    if (gross >= 0m && gross <= 9999999999999999.99m && CalculateLine(gross, taxRate).Subtotal == net)
                        candidates.Add(gross);
                }
                if (candidates.Count == 0) return false;
                prices.Add(candidates.Min());
                maximums.Add(candidates.Max());
            }
            var difference = totalAmount - prices.Sum();
            var capacity = maximums.Sum() - prices.Sum();
            if (difference < 0m || difference > capacity || decimal.Round(difference, 2) != difference) return false;
            // Yuvarlanmış net tutardan birden fazla fiyat dağılımı çıkabiliyorsa geçmiş fiyatı tahmin etme.
            var adjustableLines = 0;
            for (var index = 0; index < prices.Count; index++)
                if (maximums[index] > prices[index]) adjustableLines++;
            ambiguous = difference > 0m && difference < capacity && adjustableLines > 1;
            if (ambiguous) return false;
            for (var index = 0; index < prices.Count && difference > 0m; index++)
            {
                var adjustment = Math.Min(difference, maximums[index] - prices[index]);
                prices[index] += adjustment;
                difference -= adjustment;
            }
            return true;
        }

        private static void Validate(TaxRateEditDto dto)
        {
            Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
            if (dto.TaxRate!.Value != decimal.Round(dto.TaxRate.Value, 2))
                throw new ValidationException("VAT rate must have at most two decimal places.");
        }
    }
}
