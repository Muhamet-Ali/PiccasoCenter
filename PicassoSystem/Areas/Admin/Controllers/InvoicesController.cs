using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class InvoicesController : Controller
    {
        private readonly IInvoiceService _invoiceService;
        private readonly IEmployeeService _employeeService;

        public InvoicesController(IInvoiceService invoiceService, IEmployeeService employeeService)
        {
            _invoiceService = invoiceService;
            _employeeService = employeeService;
        }

        [HttpGet]
        public async Task<IActionResult> VatAudit(CancellationToken cancellationToken = default)
        {
            return Json(await _invoiceService.GetVatAuditAsync(cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            ViewBag.Employees = (await _employeeService.GetAllAsync(cancellationToken)).Where(employee => employee.IsActive).ToList();
            var invoices = await _invoiceService.GetAllAsync(cancellationToken);
            foreach (var invoice in invoices.Where(invoice => !invoice.EmployeeIsActive)) invoice.EmployeeName = "—";
            return View(invoices);
        }
    }
}
