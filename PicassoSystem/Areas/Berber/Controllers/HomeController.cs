using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Services;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.Extensions.Localization;
namespace PicassoSystem.Areas.Berber.Controllers
{
    [Area("Berber")]
    [Authorize(Roles = "Berber")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class HomeController : Controller
    {
        private readonly IServiceSessionService _sessionService;
        private readonly IStringLocalizer<SharedResource> _text;
        public HomeController(IServiceSessionService sessionService, IStringLocalizer<SharedResource> text)
        {
            _sessionService = sessionService;
            _text = text;
        }
        [HttpGet]
        public async Task<IActionResult> Catalog(string? query, Guid? categoryId, int page = 0, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid) return BadRequest(new { error = _text["Please enter valid search values."].Value });
            try { return Json(await _sessionService.GetCatalogAsync(query, categoryId, page, cancellationToken)); }
            catch (ValidationException exception) { return UnprocessableEntity(new { error = _text[exception.Message].Value }); }
        }
        [HttpGet]
        public async Task<IActionResult> State(CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            var model = await _sessionService.GetDashboardAsync(userId, cancellationToken);
            if (model == null) return Forbid();
            TranslateSessionWarning(model);
            return Json(new { session = model.Session });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeQuantity(Guid sessionId, Guid serviceId, int quantity, int expectedQuantity, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid) return UnprocessableEntity(new { error = _text["Please enter valid values."].Value });
            try { await _sessionService.ChangeQuantityAsync(userId, sessionId, serviceId, quantity, expectedQuantity, cancellationToken); }
            catch (ValidationException exception) { return UnprocessableEntity(new { error = _text[exception.Message].Value }); }
            var model = await _sessionService.GetDashboardAsync(userId, cancellationToken);
            if (model == null) return Forbid();
            TranslateSessionWarning(model);
            return Json(new { session = model.Session });
        }
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            var model = await _sessionService.GetDashboardAsync(userId, cancellationToken);
            if (model == null) return Forbid();
            TranslateSessionWarning(model);
            return View("Index", model);
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid sessionId, bool confirmed, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid || !confirmed || sessionId == Guid.Empty)
                return BadRequest(new { error = _text["Please confirm that you want to delete this session."].Value });
            try
            {
                if (!await _sessionService.CancelAsync(userId, sessionId, cancellationToken))
                    return NotFound(new { error = _text["This session is no longer open. Refresh the page."].Value });
                return Json(new { redirectUrl = Url.Action(nameof(Index)) });
            }
            catch (ValidationException exception) { return Conflict(new { error = _text[exception.Message].Value }); }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return Conflict(new { error = _text["The session could not be cancelled. Refresh the page and try again."].Value });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return Conflict(new { error = _text["The session could not be cancelled. Refresh the page and try again."].Value });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(string? customerName, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid) return await InvalidInput(cancellationToken);
            try { await _sessionService.StartAsync(userId, customerName, cancellationToken); }
            catch (ValidationException exception) { ModelState.AddModelError("", _text[exception.Message]); return await Index(cancellationToken); }
            return RedirectToAction(nameof(Index));
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddItem(Guid sessionId, Guid serviceId, int quantity, int? expectedQuantity, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid || !expectedQuantity.HasValue)
            {
                ModelState.Clear();
                ModelState.AddModelError("", _text["Please enter valid values."]);
            }
            else
            {
                try { await _sessionService.AddItemAsync(userId, sessionId, serviceId, quantity, expectedQuantity!.Value, cancellationToken); }
                catch (ValidationException exception) { ModelState.AddModelError("", _text[exception.Message]); }
            }
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var model = await _sessionService.GetDashboardAsync(userId, cancellationToken);
                if (model == null) return Forbid();
                Response.StatusCode = ModelState.IsValid ? 200 : 422;
                TranslateSessionWarning(model);
                return PartialView("_SessionWorkspace", model);
            }
            if (!ModelState.IsValid) return await Index(cancellationToken);
            return RedirectToAction(nameof(Index));
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(Guid sessionId, PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid) return await InvalidInput(cancellationToken);
            try { await _sessionService.CompleteAsync(userId, sessionId, paymentMethod, cancellationToken); }
            catch (ValidationException exception) { ModelState.AddModelError("", _text[exception.Message]); return await Index(cancellationToken); }
            return RedirectToAction("Completed", "Invoices", new { area = "", id = sessionId });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveItem(Guid sessionId, Guid serviceId, CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
            if (!ModelState.IsValid) return await InvalidInput(cancellationToken);
            try { await _sessionService.RemoveItemAsync(userId, sessionId, serviceId, cancellationToken); }
            catch (ValidationException exception) { ModelState.AddModelError("", _text[exception.Message]); }
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var model = await _sessionService.GetDashboardAsync(userId, cancellationToken);
                if (model == null) return Forbid();
                Response.StatusCode = ModelState.IsValid ? 200 : 422;
                TranslateSessionWarning(model);
                return PartialView("_SessionWorkspace", model);
            }
            if (!ModelState.IsValid) return await Index(cancellationToken);
            return RedirectToAction(nameof(Index));
        }
        private void TranslateSessionWarning(Application.DTOs.ServiceSessions.BarberDashboardDto model)
        {
            if (model.Session?.VatWarning != null) model.Session.VatWarning = _text[model.Session.VatWarning].Value;
        }
        private async Task<IActionResult> InvalidInput(CancellationToken cancellationToken)
        {
            ModelState.Clear();
            ModelState.AddModelError("", _text["Please enter valid values."]);
            return await Index(cancellationToken);
        }
    }
}
