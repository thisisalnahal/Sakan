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
            // Guest favourites (most reviewed) sit over the hero. The grid below it holds the newest
            // places, one full row of four or two, never repeating a featured one.
            var (ok, message, featured) = await _explore.GetFeatured(3);
            if (!ok)
                TempData["Error"] = message;

            var featuredList = featured ?? new List<ListingCardVM>();
            var (latestOk, _, latest) = await _explore.GetLatest(8, featuredList.Select(f => f.Id));

            var latestList = latest ?? new List<ListingCardVM>();
            // Only whole rows of four look tidy, so a trailing partial row is dropped.
            if (latestList.Count > 4 && latestList.Count % 4 != 0)
                latestList = latestList.Take(latestList.Count - latestList.Count % 4).ToList();

            ViewData["FeaturedListings"] = featuredList;
            ViewData["MoreListings"] = latestList;
            ViewData["HomeAreas"] = DescribeAreas(_explore.GetAvailableGovernorates());
            return View();
        }

        // "Cairo, Giza and Alexandria" built from the governorates that really have places.
        private static string DescribeAreas(List<string> governorates)
        {
            var names = governorates
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .Select(g => g.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (names.Count == 0) return string.Empty;
            if (names.Count == 1) return names[0];
            if (names.Count > 4) return string.Join(", ", names.Take(3)) + " and more";
            return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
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
