using Microsoft.Extensions.Localization;
using Application.Interfaces.Services;
using Application.DTOs.Employees;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class EmployeesController : Controller
    {
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly IEmployeeService _employeeService;

        public EmployeesController(IEmployeeService employeeService, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _employeeService = employeeService;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            var employees = await _employeeService.GetAllAsync(cancellationToken);
            var activity = await _employeeService.GetMonthlyActivityAsync(cancellationToken);
            return View(new PicassoSystem.Models.EmployeeIndexViewModel
            {
                // Silinen (pasife alınan) berberler listede gösterilmez; fatura geçmişi veritabanında korunur.
                Employees = employees.Where(employee => employee.IsActive).ToList(),
                Activity = activity.ToDictionary(item => item.EmployeeId)
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _employeeService.GetDetailsByIdAsync(id, cancellationToken);
            return model == null ? NotFound() : View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new EmployeeEditDto());
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _employeeService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();

            ViewData["EmployeeId"] = id;
            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _employeeService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();

            var result = await _employeeService.DeleteAsync(id, cancellationToken);
            if (result.Succeeded)
            {
                TempData["Success"] = "Barber deleted successfully.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, !string.IsNullOrEmpty(error.Code) && !_text[error.Code].ResourceNotFound ? _text[error.Code] : _text[error.Description]);

            ViewData["EmployeeId"] = id;
            return View("Delete", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmployeeEditDto model, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(model.Password))
                ModelState.AddModelError(nameof(model.Password), _text["Password is required."]);

            if (ModelState.IsValid)
            {
                var result = await _employeeService.CreateAsync(model, cancellationToken);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Barber created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, !string.IsNullOrEmpty(error.Code) && !_text[error.Code].ResourceNotFound ? _text[error.Code] : _text[error.Description]);
            }

            model.Password = null;
            ModelState.SetModelValue(nameof(model.Password), rawValue: null, attemptedValue: string.Empty);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Update(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _employeeService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();
            ViewData["EmployeeId"] = id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid id, EmployeeEditDto model, CancellationToken cancellationToken = default)
        {
            if (await _employeeService.GetByIdAsync(id, cancellationToken) == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                var result = await _employeeService.UpdateAsync(id, model, cancellationToken);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Barber updated successfully.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, !string.IsNullOrEmpty(error.Code) && !_text[error.Code].ResourceNotFound ? _text[error.Code] : _text[error.Description]);
            }

            model.Password = null;
            ModelState.SetModelValue(nameof(model.Password), rawValue: null, attemptedValue: string.Empty);
            ViewData["EmployeeId"] = id;
            return View(model);
        }
    }
}
