using Microsoft.Extensions.Localization;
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
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly IServiceService _serviceService;
        private readonly IServiceCategoryService _categoryService;

        public ServicesController(IServiceService serviceService, IServiceCategoryService categoryService, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _serviceService = serviceService;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            var sales = await _serviceService.GetMonthlySalesAsync(cancellationToken);
            return View(new ServiceIndexViewModel
            {
                Services = (await _serviceService.GetAllAsync(cancellationToken)).Where(service => service.IsActive && service.CategoryIsActive).ToList(),
                MonthlySales = sales.ToDictionary(item => item.ServiceId, item => item.Quantity)
            });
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
            model.Service.IsActive = true;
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
                    ModelState.AddModelError(string.Empty, _text[exception.Message]);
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
            if (await _serviceService.GetByIdAsync(id, cancellationToken) == null) return NotFound();
            model.Service.IsActive = true;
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
                    ModelState.AddModelError(string.Empty, _text[exception.Message]);
                }
            }

            await PopulateCategoriesAsync(model, cancellationToken);
            ViewData["ServiceId"] = id;
            return View(model);
        }

        [NonAction]
        public async Task<IActionResult> HardDelete(Guid id, CancellationToken cancellationToken = default)
        {
            var model = await _serviceService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            ViewData["ServiceId"] = id;
            return View(model);
        }

        [NonAction]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDeleteConfirmed(Guid id, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid) return BadRequest();
            try
            {
                if (!await _serviceService.HardDeleteAsync(id, cancellationToken)) return NotFound();
                TempData["Success"] = "Service permanently deleted.";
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
                ModelState.AddModelError(string.Empty, _text["This service is used in a session and cannot be permanently deleted. Deactivate it instead."]);
            }
            var model = await _serviceService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            ViewData["ServiceId"] = id;
            return View("HardDelete", model);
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

            TempData["Success"] = "Service deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategoriesAsync(ServiceFormViewModel model, CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAllAsync(cancellationToken);
            model.Categories = categories.Where(category => category.IsActive).Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" && !string.IsNullOrWhiteSpace(category.NameAr) ? category.NameAr : category.NameEn)
                    + (category.IsActive ? string.Empty : " (" + _text["Inactive"] + ")")
            }).ToList();
        }
    }
}
