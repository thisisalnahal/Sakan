using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.PL.Models;
using System.Diagnostics;

namespace Sakan.PL.Controllers
{
    public class HomeController : Controller
    {
        private readonly IExploreService _explore;

        public HomeController(IExploreService explore)
        {
            _explore = explore;
        }

        public async Task<IActionResult> Index()
        {
            var (ok, message, featured) = await _explore.GetFeatured(6);
            if (!ok)
                TempData["Error"] = message;

            ViewData["FeaturedListings"] = featured;
            return View();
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
