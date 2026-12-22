using Microsoft.Extensions.Localization;
using Application.DTOs.Reports;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PicassoSystem.Models;
using System.ComponentModel.DataAnnotations;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ReportsController : Controller
    {
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly IReportService _reportService;
        private readonly IEmployeeService _employeeService;

        public ReportsController(IReportService reportService, IStringLocalizer<SharedResource> text, IEmployeeService employeeService)
        {
            _text = text;
            _reportService = reportService;
            _employeeService = employeeService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            var model = await _reportService.GetOverviewAsync(cancellationToken);
            model.Employees = await ActiveEmployeesAsync(model.Employees, cancellationToken);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Barbers(string period = "30days", DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var today = now.AddHours(4).Date;
            var start = period switch { "today" => today, "7days" => today.AddDays(-6), "month" => new DateTime(today.Year, today.Month, 1), "custom" when from.HasValue => from.Value.ToDateTime(TimeOnly.MinValue), _ => today.AddDays(-29) };
            var end = period == "custom" && to.HasValue && to.Value.Year < 9999 ? to.Value.ToDateTime(TimeOnly.MinValue).AddDays(1) : today.AddDays(1);
            if (start.Year < 1900 || start > today || end <= start || (period == "custom" && (!from.HasValue || !to.HasValue || to.Value.ToDateTime(TimeOnly.MinValue) > today)))
            {
                ModelState.AddModelError(string.Empty, "Please select a valid date range ending no later than today.");
                start = today.AddDays(-29);
                end = today.AddDays(1);
            }
            var endUtc = DateTime.SpecifyKind(end.AddHours(-4), DateTimeKind.Utc);
            if (endUtc > now) endUtc = now;
            var revenue = await _reportService.GetEmployeeRevenueAsync(DateTime.SpecifyKind(start.AddHours(-4), DateTimeKind.Utc), endUtc, cancellationToken);
            ViewBag.Period = period;
            ViewBag.From = from;
            ViewBag.To = to;
            return View(await ActiveEmployeesAsync(revenue, cancellationToken));
        }

        private async Task<IReadOnlyList<EmployeePerformanceDto>> ActiveEmployeesAsync(IReadOnlyList<EmployeePerformanceDto> revenue, CancellationToken cancellationToken)
        {
            var byId = revenue.ToDictionary(item => item.EmployeeId);
            var employees = await _employeeService.GetAllAsync(cancellationToken);
            return employees.Where(employee => employee.IsActive)
                .Select(employee => byId.TryGetValue(employee.Id, out var item) ? item : new EmployeePerformanceDto { EmployeeId = employee.Id, EmployeeName = employee.Name })
                .OrderByDescending(item => item.NetRevenue).ThenBy(item => item.EmployeeName).ThenBy(item => item.EmployeeId).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Report(ReportRequestDto request, CancellationToken cancellationToken = default)
        {
            var model = new ReportPageViewModel { Request = request };
            if (ModelState.IsValid)
            {
                try
                {
                    model.Report = await _reportService.GetReportAsync(request, cancellationToken);
                    model.Request = model.Report.Request;
                }
                catch (ValidationException exception)
                {
                    ModelState.AddModelError(string.Empty, _text[exception.Message]);
                }
            }
            return View(model);
        }
    }
}
