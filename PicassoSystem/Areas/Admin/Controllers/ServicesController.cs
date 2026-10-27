using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PicassoSystem.Models;
using System.ComponentModel.DataAnnotations;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly IServiceService _serviceService;
        private readonly IServiceCategoryService _categoryService;

        public ServicesController(IServiceService serviceService, IServiceCategoryService categoryService)
        {
            _serviceService = serviceService;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View(await _serviceService.GetAllAsync(cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
        {
            var model = new ServiceFormViewModel();
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceFormViewModel model, CancellationToken cancellationToken = default)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _serviceService.CreateAsync(model.Service, cancellationToken);
                    TempData["Success"] = "Service created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (ValidationException exception)
                {
                    ModelState.AddModelError(string.Empty, exception.Message);
                }
            }

            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Update(Guid id, CancellationToken cancellationToken = default)
        {
            var service = await _serviceService.GetByIdAsync(id, cancellationToken);
            if (service == null)
                return NotFound();

            var model = new ServiceFormViewModel { Service = service };
            await PopulateCategoriesAsync(model, cancellationToken);
            ViewData["ServiceId"] = id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid id, ServiceFormViewModel model, CancellationToken cancellationToken = default)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (!await _serviceService.UpdateAsync(id, model.Service, cancellationToken))
                        return NotFound();

                    TempData["Success"] = "Service updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (ValidationException exception)
                {
                    ModelState.AddModelError(string.Empty, exception.Message);
                }
            }

            await PopulateCategoriesAsync(model, cancellationToken);
            ViewData["ServiceId"] = id;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _serviceService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();

            ViewData["ServiceId"] = id;
            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken = default)
        {
            if (!await _serviceService.DeleteAsync(id, cancellationToken))
                return NotFound();

            TempData["Success"] = "Service deactivated successfully. Previous transactions have been preserved.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategoriesAsync(ServiceFormViewModel model, CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAllAsync(cancellationToken);
            model.Categories = categories.Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.NameEn + (category.IsActive ? string.Empty : " (Inactive)")
            }).ToList();
        }
    }
}
