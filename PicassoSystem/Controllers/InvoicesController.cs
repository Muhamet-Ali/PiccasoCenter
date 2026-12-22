using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace PicassoSystem.Controllers
{
    [Authorize(Roles = "Admin,Berber")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class InvoicesController : Controller
    {
        private readonly IInvoiceService _invoiceService;

        public InvoicesController(IInvoiceService invoiceService)
        {
            _invoiceService = invoiceService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken = default)
        {
            if (!TryGetEmployeeUserId(out var employeeUserId))
                return Forbid();
            var invoice = await _invoiceService.GetByIdAsync(id, employeeUserId, cancellationToken);
            if (invoice == null)
                return NotFound();
            HideDeletedForAdmin(invoice);
            return View(invoice);
        }

        [HttpGet]
        public async Task<IActionResult> Print(Guid id, CancellationToken cancellationToken = default)
        {
            if (!TryGetEmployeeUserId(out var employeeUserId))
                return Forbid();
            var invoice = await _invoiceService.GetByIdAsync(id, employeeUserId, cancellationToken);
            if (invoice == null)
                return NotFound();
            HideDeletedForAdmin(invoice);
            ViewData["AutoPrint"] = true;
            return View(invoice);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPdf(Guid id, CancellationToken cancellationToken = default)
        {
            if (!TryGetEmployeeUserId(out var employeeUserId))
                return Forbid();
            var invoice = await _invoiceService.GetByIdAsync(id, employeeUserId, cancellationToken);
            if (invoice == null)
                return NotFound();
            HideDeletedForAdmin(invoice);
            ViewData["DownloadPdf"] = true;
            return View("Print", invoice);
        }

        [HttpGet]
        public async Task<IActionResult> Completed(Guid id, CancellationToken cancellationToken = default)
        {
            if (!TryGetEmployeeUserId(out var employeeUserId))
                return Forbid();
            var invoice = await _invoiceService.GetCompletedBySessionIdAsync(id, employeeUserId, cancellationToken);
            if (invoice == null)
                return NotFound();
            HideDeletedForAdmin(invoice);
            return View(invoice);
        }

        private void HideDeletedForAdmin(Application.DTOs.Invoices.InvoiceDetailDto invoice)
        {
            if (!User.IsInRole("Admin")) return;
            if (!invoice.EmployeeIsActive) invoice.EmployeeName = "—";
            foreach (var item in invoice.Items.Where(item => !item.IsActive)) { item.NameEn = "—"; item.NameAr = "—"; }
        }

        private bool TryGetEmployeeUserId(out Guid? employeeUserId)
        {
            employeeUserId = null;
            if (User.IsInRole("Admin"))
                return true;
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || userId == Guid.Empty)
                return false;
            employeeUserId = userId;
            return true;
        }
    }
}
