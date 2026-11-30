using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.Booking;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminBookingsController : AdminBaseController
    {
        private readonly IBookingService _bookingService;
        private const int DefaultPageSize = 10;

        public AdminBookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpGet]
        public IActionResult Index(
            BookingStatus? status,
            string? guestId,
            DateTime? fromUtc,
            DateTime? toUtc,
            int page = 1,
            int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = DefaultPageSize;

            var result = _bookingService.Search(status, guestId, fromUtc, toUtc, page, pageSize);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            ViewBag.Status = status;
            ViewBag.GuestId = guestId;
            ViewBag.FromUtc = fromUtc;
            ViewBag.ToUtc = toUtc;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = result.TotalCount;

            return View(result.Data ?? new List<BookingListItemVM>());
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _bookingService.GetDetails(id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Booking not found." : result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }
    }
}