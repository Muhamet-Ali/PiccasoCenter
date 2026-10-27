using Application.DTOs.ServiceCategories;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PicassoSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ServiceCategoriesController : Controller
    {
        private readonly IServiceCategoryService _categoryService;

        public ServiceCategoriesController(IServiceCategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View(await _categoryService.GetAllAsync(cancellationToken));
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new ServiceCategoryEditDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceCategoryEditDto model, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
                return View(model);

            await _categoryService.CreateAsync(model, cancellationToken);
            TempData["Success"] = "Service category created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _categoryService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();

            ViewData["CategoryId"] = id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid id, ServiceCategoryEditDto model, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
            {
                ViewData["CategoryId"] = id;
                return View(model);
            }

            if (!await _categoryService.UpdateAsync(id, model, cancellationToken))
                return NotFound();

            TempData["Success"] = "Service category updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _categoryService.GetByIdAsync(id, cancellationToken);
            if (model == null)
                return NotFound();

            ViewData["CategoryId"] = id;
            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken = default)
        {
            if (!await _categoryService.DeleteAsync(id, cancellationToken))
                return NotFound();

            TempData["Success"] = "Service category deactivated successfully. Linked services have been preserved.";
            return RedirectToAction(nameof(Index));
        }
    }
}
