using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Security.Claims;

namespace PicassoSystem.Areas.Berber.Controllers
{
    [Area("Berber")]
    [Authorize(Roles = "Berber")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class AppointmentsController : Controller
    {
        private readonly IAppointmentManagementService _appointmentService;
        private readonly ILogger<AppointmentsController> _logger;
        private readonly IStringLocalizer<SharedResource> _text;

        public AppointmentsController(IAppointmentManagementService appointmentService, ILogger<AppointmentsController> logger, IStringLocalizer<SharedResource> text)
        {
            _appointmentService = appointmentService;
            _logger = logger;
            _text = text;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            if (!TryGetUserId(out var userId)) return Forbid();
            return View(await _appointmentService.GetUpcomingForUserAsync(userId, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Upcoming(CancellationToken cancellationToken = default)
        {
            if (!TryGetUserId(out var userId)) return Forbid();
            return Json(await _appointmentService.GetUpcomingForUserAsync(userId, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Count(CancellationToken cancellationToken = default)
        {
            if (!TryGetUserId(out var userId)) return Forbid();
            return Json(new { count = await _appointmentService.GetUpcomingCountForUserAsync(userId, cancellationToken) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
        {
            if (!TryGetUserId(out var userId)) return Forbid();
            if (!ModelState.IsValid) return BadRequest(new { message = _text["Please select a valid appointment."].Value });
            try
            {
                if (!await _appointmentService.DeleteUpcomingForUserAsync(id, userId, cancellationToken))
                    return NotFound(new { message = _text["This appointment is no longer available."].Value });
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { id, count = await _appointmentService.GetUpcomingCountForUserAsync(userId, cancellationToken) });
                TempData["AppointmentMessage"] = "Appointment deleted.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) { return SaveError(exception); }
            catch (SqlException exception) { return SaveError(exception); }
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId != Guid.Empty;
        }

        private IActionResult SaveError(Exception exception)
        {
            _logger.LogError(exception, "Barber appointment deletion failed.");
            return Conflict(new { message = _text["The appointment could not be deleted. Refresh and try again."].Value });
        }
    }
}
