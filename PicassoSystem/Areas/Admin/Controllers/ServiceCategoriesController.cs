using Microsoft.Extensions.Localization;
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
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly IServiceCategoryService _categoryService;

        public ServiceCategoriesController(IServiceCategoryService categoryService, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            return View((await _categoryService.GetAllAsync(cancellationToken)).Where(category => category.IsActive).ToList());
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
            model.IsActive = true;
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
            if (await _categoryService.GetByIdAsync(id, cancellationToken) == null) return NotFound();
            model.IsActive = true;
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

        [NonAction]
        public async Task<IActionResult> HardDelete(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _categoryService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            ViewData["CategoryId"] = id;
            return View(model);
        }

        [NonAction]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDeleteConfirmed(Guid id, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid) return BadRequest();
            try
            {
                if (!await _categoryService.HardDeleteAsync(id, cancellationToken)) return NotFound();
                TempData["Success"] = "Service category permanently deleted.";
                return RedirectToAction(nameof(Index));
            }
            catch (System.ComponentModel.DataAnnotations.ValidationException exception)
            {
                ModelState.AddModelError(string.Empty, _text[exception.Message]);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return NotFound(); }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException exception)
                when (exception.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
            {
                // Kontrolden sonra yeni bağlantı kurulursa FK silmeyi engeller.
                ModelState.AddModelError(string.Empty, _text["This category contains services. Move or permanently delete those services first."]);
            }
            var model = await _categoryService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            ViewData["CategoryId"] = id;
            return View("HardDelete", model);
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

            TempData["Success"] = "Service category deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
