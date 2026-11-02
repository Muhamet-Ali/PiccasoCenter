using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using PicassoSystem.Models;
using System.Diagnostics;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace PicassoSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly IStringLocalizer<SharedResource> _text;
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public HomeController(ILogger<HomeController> logger,
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager, IStringLocalizer<SharedResource> text)
        {
            _text = text;
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Home", new { area = "Admin" });

                if (User.IsInRole("Berber"))
                    return RedirectToAction("Index", "Home", new { area = "Berber" });
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("Login")]
        [RequestSizeLimit(16 * 1024)]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Index(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Password = string.Empty;
                return View(model);
            }

            var identifier = model.Identifier!.Trim();
            var password = model.Password!;
            model.Password = string.Empty;
            ModelState.Remove(nameof(LoginViewModel.Password));

            var user = await _userManager.FindByNameAsync(identifier)
                ?? await _userManager.FindByEmailAsync(identifier);

            if (user != null && user.IsActive)
            {
                var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    var area = roles.Contains("Admin") ? "Admin"
                        : roles.Contains("Berber") ? "Berber" : null;

                    if (area != null)
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return RedirectToAction("Index", "Home", new { area });
                    }
                }
            }

            ModelState.AddModelError(string.Empty,
                _text["Unable to sign in. Check your credentials or try again later."]);
            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Index), new { area = "" });
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
