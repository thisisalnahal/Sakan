using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminReviewsController : AdminBaseController
    {
        private readonly IReviewService _reviewService;

        public AdminReviewsController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        public IActionResult UserReviews(int? rating, DateTime? fromDate, DateTime? toDate, int page = 1)
        {
            var result = _reviewService.GetUserReviews(rating, fromDate, toDate, page, 10);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            ViewBag.TotalCount = result.TotalCount;
            ViewBag.Page = page;
            return View(result.Items);
        }

        public IActionResult ListingReviews(int? rating, DateTime? fromDate, DateTime? toDate, int page = 1)
        {
            var result = _reviewService.GetListingReviews(rating, fromDate, toDate, page, 10);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            ViewBag.TotalCount = result.TotalCount;
            ViewBag.Page = page;
            return View(result.Items);
        }
    }
}