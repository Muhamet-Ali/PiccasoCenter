using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace PicassoSystem.Areas.Berber.Controllers
{
    [Area("Berber")]
    [Authorize(Roles = "Berber")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class SessionsController : Controller
    {
        private readonly IServiceSessionService _sessionService;

        public SessionsController(IServiceSessionService sessionService)
        {
            _sessionService = sessionService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || userId == Guid.Empty)
                return Forbid();
            return View(await _sessionService.GetHistoryAsync(userId, cancellationToken));
        }
    }
}
