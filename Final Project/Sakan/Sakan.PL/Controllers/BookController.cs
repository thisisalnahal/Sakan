using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest)]
    public class BookController : UserBaseController
    {
        private readonly IBookingCommandService _commands;
        private readonly IPricingService _pricing;
        private readonly IListingService _listings;
        private readonly IUserProfileService _profiles;
        private readonly IAvailabilityService _availability;
        private readonly IMyPaymentMethodService _paymentMethods;

        public BookController(
            IBookingCommandService commands,
            IPricingService pricing,
            IListingService listings,
            IUserProfileService profiles,
            IAvailabilityService availability,
            IMyPaymentMethodService paymentMethods)
        {
            _commands = commands;
            _pricing = pricing;
            _listings = listings;
            _profiles = profiles;
            _availability = availability;
            _paymentMethods = paymentMethods;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int listingId, PricingPeriod period, DateTime checkIn, int units = 1, int guests = 1)
        {
            var checkOut = RentalPlan.ComputeCheckOut(period, checkIn, units);

            var form = new CreateBookingVM
            {
                ListingId = listingId,
                RentalType = period,
                Units = units,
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

            var today = EgyptTime.ToCairo(DateTime.UtcNow).Date;
            if (listing.Data.Status != ListingStatus.Published || !listing.Data.IsUnitActive)
                vm.QuoteError = "This listing is not available for booking.";
            else if (checkIn.Date < today)
                vm.QuoteError = "Check-in date cannot be in the past.";
            else if (checkOut.Date <= checkIn.Date)
                vm.QuoteError = "Check-out must be after check-in.";
            else if (guests < 1 || guests > listing.Data.MaxGuests)
                vm.QuoteError = $"This unit allows between 1 and {listing.Data.MaxGuests} guest(s).";
            else
            {
                var checkInUtc = EgyptTime.ToUtc(checkIn.Date + listing.Data.CheckInTime.ToTimeSpan());
                var checkOutUtc = EgyptTime.ToUtc(checkOut.Date + listing.Data.CheckOutTime.ToTimeSpan());
                if (checkInUtc <= DateTime.UtcNow)
                    vm.QuoteError = "The listing's check-in time has already passed for this date.";
                else
                {
                    var availability = await _availability.IsAvailable(listing.Data.RentalUnitId, checkInUtc, checkOutUtc);
                    if (!availability.Success)
                        vm.QuoteError = availability.Message;
                    else if (!availability.Data)
                        vm.QuoteError = "These dates are not available. Try other dates.";
                }
            }

            if (vm.QuoteError == null)
            {
                var quote = await _pricing.QuotePlan(listingId, period, checkIn, units);
                if (quote.Success && quote.Data != null)
                {
                    vm.Quote = quote.Data;
                    var plan = BookingInstallmentCalculator.CreateMonthlyPlan(
                        0, quote.Data.BaseAmount, checkIn, checkOut, DateTime.UtcNow);
                    vm.InstallmentCount = plan.Count;
                    vm.InitialRentalInstallment = plan.Count == 0 ? quote.Data.BaseAmount : plan[0].Amount;
                    vm.AmountDueNow = vm.InitialRentalInstallment + quote.Data.SecurityDepositAmount;
                }
                else
                    vm.QuoteError = quote.Message;
            }

            var methods = _paymentMethods.GetMine(CurrentUserId);
            vm.PaymentMethods = methods.Success
                ? methods.Data.Where(m => !m.IsExpired).ToList()
                : new List<Sakan.BLL.ModelVM.Accounts.PaymentMethodVM>();

            var usableMethod = vm.PaymentMethods
                .Where(m => vm.Quote != null && m.Balance >= vm.AmountDueNow)
                .OrderByDescending(m => m.IsDefault)
                .ThenBy(m => m.Id)
                .FirstOrDefault();

            if (usableMethod != null)
            {
                form.PaymentMethodId = usableMethod.Id;
                vm.HasDefaultPaymentMethod = true;
            }
            else
            {
                form.PaymentMethodId = 0;
                vm.HasDefaultPaymentMethod = false;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingVM form)
        {
            form.CheckOutDate = RentalPlan.ComputeCheckOut(form.RentalType, form.CheckInDate, form.Units);

            IActionResult Back() => RedirectToAction(nameof(Create), new
            {
                listingId = form.ListingId,
                period = form.RentalType,
                checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                units = form.Units,
                guests = form.NumberOfGuests
            });

            if (form.PaymentMethodId <= 0)
            {
                TempData["Error"] = "Please select a payment method with sufficient balance.";
                return Back();
            }

            var quote = await _pricing.QuotePlan(form.ListingId, form.RentalType, form.CheckInDate, form.Units);
            if (!quote.Success || quote.Data == null)
            {
                TempData["Error"] = quote.Message;
                return Back();
            }

            var paymentMethods = _paymentMethods.GetMine(CurrentUserId);
            var selectedMethod = paymentMethods.Success
                ? paymentMethods.Data.FirstOrDefault(m => m.Id == form.PaymentMethodId && !m.IsExpired)
                : null;

            if (selectedMethod == null)
            {
                TempData["Error"] = "Please select an active payment method.";
                return Back();
            }

            var initialInstallment = BookingInstallmentCalculator.FirstInstallmentAmount(
                quote.Data.BaseAmount, form.CheckInDate, form.CheckOutDate);
            var amountDueNow = initialInstallment + quote.Data.SecurityDepositAmount;
            if (selectedMethod.Balance < amountDueNow)
            {
                TempData["Error"] = "The selected payment method has insufficient balance for the first installment and security deposit.";
                return Back();
            }

            var result = await _commands.Create(CurrentUserId, form);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return Back();
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Details", "Trips", new { id = result.Data });
        }
    }
}
