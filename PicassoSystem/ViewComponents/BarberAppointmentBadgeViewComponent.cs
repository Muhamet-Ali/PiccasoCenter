using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace PicassoSystem.ViewComponents
{
    public class BarberAppointmentBadgeViewComponent : ViewComponent
    {
        private readonly IAppointmentManagementService _appointmentService;

        public BarberAppointmentBadgeViewComponent(IAppointmentManagementService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        public async Task<IViewComponentResult> InvokeAsync(bool header = false)
        {
            var count = 0;
            if (HttpContext.User.IsInRole("Berber")
                && Guid.TryParse(HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && userId != Guid.Empty)
            {
                var key = nameof(BarberAppointmentBadgeViewComponent) + userId;
                if (HttpContext.Items.TryGetValue(key, out var cached) && cached is int cachedCount) count = cachedCount;
                else
                {
                    count = await _appointmentService.GetUpcomingCountForUserAsync(userId, HttpContext.RequestAborted);
                    HttpContext.Items[key] = count;
                }
            }
            return View(header ? "Header" : "Default", count);
        }
    }
}
