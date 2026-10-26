using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PicassoSystem.Areas.Berber.Controllers
{
    [Area("Berber")]
    [Authorize(Roles = "Berber")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
