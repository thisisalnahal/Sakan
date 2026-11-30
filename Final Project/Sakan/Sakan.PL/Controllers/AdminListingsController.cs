using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.Listing;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminListingsController : AdminBaseController
    {
        private readonly IListingService _listingService;
        private const int DefaultPageSize = 10;

        public AdminListingsController(IListingService listingService)
        {
            _listingService = listingService;
        }

        [HttpGet]
        public IActionResult Index(ListingStatus? status, string? term, int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = DefaultPageSize;

            var result = _listingService.Search(status, term, page, pageSize);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            ViewBag.Status = status;
            ViewBag.Term = term;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = result.TotalCount;

            return View(result.Data ?? new List<ListingListItemVM>());
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _listingService.GetDetails(id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Listing not found." : result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Suspend(int id, string reason)
        {
            var result = _listingService.Suspend(id, reason, AdminId);
            if (result.Success)
            {
                TempData["Success"] = string.IsNullOrWhiteSpace(result.Message) ? "Listing suspended successfully." : result.Message;
            }
            else
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Failed to suspend listing." : result.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unsuspend(int id, string reason)
        {
            var result = _listingService.Unsuspend(id, reason, AdminId);
            if (result.Success)
            {
                TempData["Success"] = string.IsNullOrWhiteSpace(result.Message) ? "Listing unsuspended successfully." : result.Message;
            }
            else
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Failed to unsuspend listing." : result.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}