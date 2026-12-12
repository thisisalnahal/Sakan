
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Listing;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous] 
    public class ExploreController : Controller
    {
        private readonly IExploreService _exploreService;
        private readonly IListingService _listings;

        public ExploreController(IExploreService exploreService, IListingService listings)
        {
            _exploreService = exploreService;
            _listings = listings;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ExploreFilterVM filter)
        {
            var result = await _exploreService.Search(filter);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return View(new ExploreVM { Filter = filter });
            }

            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _listings.GetDetails(id);
            if (!result.Success || result.Data == null || result.Data.Status != ListingStatus.Published)
            {
                TempData["Error"] = "This listing is not available.";
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }


    }
}

