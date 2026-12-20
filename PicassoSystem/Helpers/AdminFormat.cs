using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace PicassoSystem.Helpers
{
    // Admin panelindeki tutar, tarih ve fatura numarası görünümü tek yerden biçimlenir.
    public static class AdminFormat
    {
        private const int AbuDhabiOffsetHours = 4;

        public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        public static string Currency => IsArabic ? "د.إ" : "AED";

        public static string MoneyText(decimal value)
        {
            return value.ToString("N2", CultureInfo.CurrentCulture) + " " + Currency;
        }

        public static IHtmlContent Money(decimal value)
        {
            return new HtmlString("<bdi class=\"ui-money\">" + HtmlEncoder.Default.Encode(MoneyText(value)) + "</bdi>");
        }

        public static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }

        // Veritabanındaki UTC zamanı yalnızca görüntüleme için Abu Dabi saatine çevrilir.
        public static DateTime ToLocal(DateTime utc)
        {
            return utc.AddHours(AbuDhabiOffsetHours);
        }

        public static string Date(DateTime utc, string format = "dd MMM yyyy, HH:mm")
        {
            return ToLocal(utc).ToString(format, CultureInfo.CurrentCulture);
        }

        public static IHtmlContent InvoiceChip(string invoiceNumber)
        {
            var full = invoiceNumber ?? string.Empty;
            var shortText = full.Length > 10 ? full[..8] + "…" : full;
            var encoded = HtmlEncoder.Default.Encode(full);
            return new HtmlString("<bdi class=\"ui-chip\" title=\"" + encoded + "\">" + HtmlEncoder.Default.Encode(shortText) + "</bdi>");
        }

        public static string Initials(string? name)
        {
            var parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "—";
            var first = StringInfo.GetNextTextElement(parts[0]);
            return parts.Length > 1 ? first + StringInfo.GetNextTextElement(parts[^1]) : first;
        }

        public static string LocalName(string nameEn, string? nameAr)
        {
            return IsArabic && !string.IsNullOrWhiteSpace(nameAr) ? nameAr : nameEn;
        }
    }
}
