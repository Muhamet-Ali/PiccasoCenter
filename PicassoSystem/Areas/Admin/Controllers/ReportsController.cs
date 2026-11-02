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

        public ReportsController(IReportService reportService, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _reportService = reportService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View(await _reportService.GetTotalTaxAsync(cancellationToken));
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
