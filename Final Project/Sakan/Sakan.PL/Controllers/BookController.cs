using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest)]
    public class BookController : UserBaseController
    {
        private readonly IBookingCommandService _commands;
        private readonly IPricingService _pricing;
        private readonly IListingService _listings;
        private readonly IUserProfileService _profiles;

        public BookController(
            IBookingCommandService commands,
            IPricingService pricing,
            IListingService listings,
            IUserProfileService profiles)
        {
            _commands = commands;
            _pricing = pricing;
            _listings = listings;
            _profiles = profiles;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int listingId, DateTime checkIn, DateTime checkOut, int guests = 1)
        {
            var form = new CreateBookingVM
            {
                ListingId = listingId,
                CheckInDate = checkIn,
                CheckOutDate = checkOut,
                NumberOfGuests = guests
            };

            var listing = _listings.GetDetails(listingId);
            if (!listing.Success || listing.Data == null)
            {
                TempData["Error"] = "Listing not found.";
                return RedirectToAction("Index", "Home");
            }

            var vm = new BookCreateVM
            {
                Form = form,
                ListingTitle = listing.Data.Title,
                RequiresHostApproval = listing.Data.RequiresHostApproval
            };

            var quote = await _pricing.Quote(listingId, checkIn, checkOut);
            if (quote.Success)
                vm.Quote = quote.Data;
            else
                vm.QuoteError = quote.Message;

            var defaultMethod = await _profiles.GetDefaultPaymentMethodId(CurrentUserId);
            if (defaultMethod.Success && defaultMethod.Data.HasValue)
            {
                form.PaymentMethodId = defaultMethod.Data.Value;
                vm.HasDefaultPaymentMethod = true;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingVM form)
        {
            var result = await _commands.Create(CurrentUserId, form);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Details", "Trips", new { id = result.Data });
        }
    }
}