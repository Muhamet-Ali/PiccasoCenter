using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Services;
using PicassoSystem.Models;
using Application.DTOs.Invoices;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class HomeController : Controller
    {
        private readonly IInvoiceService _invoiceService;
        private readonly IInvoiceTaxRateService _taxRateService;
        private readonly IReportService _reportService;
        private readonly IAppointmentManagementService _appointmentService;
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly ILogger<HomeController> _logger;

        public HomeController(IInvoiceService invoiceService, IInvoiceTaxRateService taxRateService,
            IReportService reportService, IAppointmentManagementService appointmentService,
            IStringLocalizer<SharedResource> text, ILogger<HomeController> logger)
        {
            _invoiceService = invoiceService;
            _taxRateService = taxRateService;
            _reportService = reportService;
            _appointmentService = appointmentService;
            _text = text;
            _logger = logger;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View(await CreateDashboardModelAsync(null, cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTaxRate([Bind(Prefix = "TaxRateForm")] TaxRateEditDto model, CancellationToken cancellationToken = default)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _taxRateService.UpdateAsync(model, cancellationToken);
                    TempData["Success"] = "VAT rate updated. Existing invoices have not changed.";
                    return RedirectToAction(nameof(Index));
                }
                catch (ValidationException exception)
                {
                    ModelState.AddModelError("TaxRateForm.TaxRate", _text[exception.Message]);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    _logger.LogError(exception, "VAT settings could not be saved.");
                    ModelState.AddModelError(string.Empty, _text["The VAT rate could not be saved. Please try again."]);
                }
            }
            ViewData["OpenTaxRateEditor"] = true;
            return View("Index", await CreateDashboardModelAsync(model, cancellationToken));
        }

        private async Task<AdminDashboardViewModel> CreateDashboardModelAsync(TaxRateEditDto? taxRateForm, CancellationToken cancellationToken)
        {
            // Ay sınırları raporlarla aynı şekilde Abu Dabi (UTC+4) takvimine göredir.
            var nowLocal = DateTime.UtcNow.AddHours(4);
            var monthStart = new DateTime(nowLocal.Year, nowLocal.Month, 1);
            var monthStartUtc = DateTime.SpecifyKind(monthStart.AddHours(-4), DateTimeKind.Utc);
            var model = new AdminDashboardViewModel
            {
                RankingMonth = monthStart,
                TopEmployees = await _invoiceService.GetTopEmployeesAsync(monthStartUtc, monthStartUtc.AddMonths(1), cancellationToken),
                Summary = await _invoiceService.GetDashboardSummaryAsync(cancellationToken),
                LatestInvoices = await _invoiceService.GetLatestFiveAsync(cancellationToken),
                Trend = await _reportService.GetRevenueTrendAsync(cancellationToken),
                TodayAppointments = (await _appointmentService.GetCurrentWeekSummaryAsync(cancellationToken)).Today
            };
            if (model.TopEmployees.Count == 0)
            {
                model.TopEmployees = await _invoiceService.GetTopEmployeesAsync(
                    new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc), DateTime.UtcNow.AddDays(1), cancellationToken);
                model.TopEmployeesAllTime = true;
            }
            try
            {
                model.CurrentTaxRate = await _taxRateService.GetCurrentRateAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ValidationException)
            {
                _logger.LogError(exception, "VAT settings could not be read.");
                model.TaxRateError = _text["The VAT settings could not be read."].Value;
            }
            model.TaxRateForm = taxRateForm ?? new TaxRateEditDto { TaxRate = model.CurrentTaxRate };
            return model;
        }
    }
}

