using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Services;
using PicassoSystem.Models;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly IInvoiceService _invoiceService;

        public HomeController(IInvoiceService invoiceService)
        {
            _invoiceService = invoiceService;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var model = new AdminDashboardViewModel
            {
                RankingMonth = monthStart,
                TopEmployees = await _invoiceService.GetTopEmployeesAsync(monthStart, monthStart.AddMonths(1), cancellationToken),
                Summary = await _invoiceService.GetDashboardSummaryAsync(cancellationToken),
                LatestInvoices = await _invoiceService.GetLatestFiveAsync(cancellationToken)
            };
            return View(model);
        }
    }
}

