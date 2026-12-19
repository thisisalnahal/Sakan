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
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
