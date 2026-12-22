using Microsoft.Extensions.Localization;
using Application.DTOs.Appointments;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PicassoSystem.Models;
using System.ComponentModel.DataAnnotations;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class AppointmentsController : Controller
    {
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly IAppointmentManagementService _appointmentService;
        private readonly IEmployeeService _employeeService;
        private readonly ILogger<AppointmentsController> _logger;

        public AppointmentsController(IAppointmentManagementService appointmentService, IEmployeeService employeeService,
            ILogger<AppointmentsController> logger, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _appointmentService = appointmentService;
            _employeeService = employeeService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View(new AppointmentCalendarViewModel
            {
                Employees = (await _employeeService.GetAllAsync(cancellationToken)).Where(employee => employee.IsActive).ToList(),
                TimeZoneId = "Asia/Dubai",
                WeekSummary = await _appointmentService.GetCurrentWeekSummaryAsync(cancellationToken)
            });
        }

        [HttpGet]
        public async Task<IActionResult> Week(Guid? employeeId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = _text["Please select a valid week."].Value });
            try
            {
                return Json(await _appointmentService.GetWeekAsync(employeeId, startsAt.UtcDateTime, endsAt.UtcDateTime, cancellationToken));
            }
            catch (ValidationException exception)
            {
                return BadRequest(new { message = _text[exception.Message].Value });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentEditDto model, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
                return InvalidModel();
            try
            {
                var id = await _appointmentService.CreateAsync(model, cancellationToken);
                return Json(new { id });
            }
            catch (ValidationException exception) { return Conflict(new { message = _text[exception.Message].Value }); }
            catch (DbUpdateException exception) { return SaveError(exception); }
            catch (SqlException exception) { return SaveError(exception); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid id, AppointmentEditDto model, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
                return InvalidModel();
            try
            {
                if (!await _appointmentService.UpdateAsync(id, model, cancellationToken))
                    return NotFound(new { message = _text["This appointment no longer exists. Refresh the calendar."].Value });
                return Json(new { id });
            }
            catch (ValidationException exception) { return Conflict(new { message = _text[exception.Message].Value }); }
            catch (DbUpdateException exception) { return SaveError(exception); }
            catch (SqlException exception) { return SaveError(exception); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                if (!await _appointmentService.DeleteAsync(id, cancellationToken))
                    return NotFound(new { message = _text["This appointment no longer exists. Refresh the calendar."].Value });
                return Json(new { id });
            }
            catch (DbUpdateException exception) { return SaveError(exception); }
            catch (SqlException exception) { return SaveError(exception); }
        }

        // Müşteri adı/telefon hatası varsa genel saat mesajı yerine o alanın mesajı gösterilir.
        private IActionResult InvalidModel()
        {
            var customerError = new[] { nameof(AppointmentEditDto.CustomerName), nameof(AppointmentEditDto.CustomerPhone) }
                .Select(key => ModelState[key]?.Errors.FirstOrDefault()?.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrEmpty(message));
            return BadRequest(new { message = _text[customerError ?? "Please select a barber and valid start and end times."].Value });
        }

        private IActionResult SaveError(Exception exception)
        {
            _logger.LogError(exception, "Appointment change could not be saved.");
            return Conflict(new { message = _text["The appointment could not be saved. Refresh the calendar and try again."].Value });
        }
    }
}
