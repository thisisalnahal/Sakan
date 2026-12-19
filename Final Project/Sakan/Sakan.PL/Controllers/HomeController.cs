using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Listings;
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
            // Three featured places sit over the hero, and eight more fill the grid below it.
            var (ok, message, listings) = await _explore.GetFeatured(11);
            if (!ok)
                TempData["Error"] = message;

            var all = listings ?? new List<ListingCardVM>();
            ViewData["FeaturedListings"] = all.Take(3).ToList();
            ViewData["MoreListings"] = all.Skip(3).Take(8).ToList();
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Reached through UseStatusCodePagesWithReExecute: a 404, 403 and so on become a page
        // that carries the real status code back to the browser.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult StatusPage(int code = 404)
        {
            var status = code is >= 400 and <= 599 ? code : StatusCodes.Status404NotFound;
            Response.StatusCode = status;
            return View(status);
        }
    }
}
