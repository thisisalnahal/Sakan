using Microsoft.Extensions.Options;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Profiles;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PricingService : IPricingService
    {
        private readonly IListingRepository _listingRepo;
        private readonly IOptions<PlatformOptions> _options;

        public PricingService(IListingRepository listingRepo, IOptions<PlatformOptions> options)
        {
            _listingRepo = listingRepo;
            _options = options;
        }

        public Task<(bool Success, string Message, PriceQuoteVM? Data)> Quote(int listingId, DateTime checkInDate, DateTime checkOutDate)
        {
            var nights = (checkOutDate.Date - checkInDate.Date).Days;
            if (nights <= 0)
                return Result(false, "Check-out must be after check-in.", null);

            var listingResult = _listingRepo.GetDetails(listingId);
            if (!listingResult.Success || listingResult.Data == null)
                return Result(false, listingResult.Message, null);

            var listing = listingResult.Data;

            if (listing.Status != ListingStatus.Published)
                return Result(false, "This listing is not available for booking.", null);

            if (listing.MinStayDays.HasValue && nights < listing.MinStayDays.Value)
                return Result(false, $"Minimum stay is {listing.MinStayDays} nights.", null);

            if (listing.MaxStayDays.HasValue && nights > listing.MaxStayDays.Value)
                return Result(false, $"Maximum stay is {listing.MaxStayDays} nights.", null);

            var rental = PricingCalculator.CalculateRental(listing.Prices, checkInDate, checkOutDate);
            if (!rental.Success)
                return Result(false, rental.Message, null);

            var rate = _options.Value.CommissionRate;

            var quote = new PriceQuoteVM
            {
                Nights = nights,
                CheckOut = checkOutDate.Date,
                BaseAmount = rental.Rental,
                SecurityDepositAmount = listing.SecurityDepositAmount,
                CommissionRate = rate,
                CommissionAmount = Math.Round(rental.Rental * rate, 2),
                TotalAmount = rental.Rental + listing.SecurityDepositAmount,
                Currency = listing.Currency
            };

            return Result(true, "", quote);
        }

        public Task<(bool Success, string Message, PriceQuoteVM? Data)> QuotePlan(int listingId, PricingPeriod period, DateTime checkInDate, int units)
        {
            if (units < 1 || units > RentalPlan.MaxUnits)
                return Result(false, "Invalid rental duration.", null);

            var checkOut = RentalPlan.ComputeCheckOut(period, checkInDate, units);
            var nights = (checkOut.Date - checkInDate.Date).Days;

            var listingResult = _listingRepo.GetDetails(listingId);
            if (!listingResult.Success || listingResult.Data == null)
                return Result(false, listingResult.Message, null);

            var listing = listingResult.Data;

            if (listing.Status != ListingStatus.Published)
                return Result(false, "This listing is not available for booking.", null);

            var price = listing.Prices.FirstOrDefault(p => p.PricingPeriod == period);
            if (price == null)
                return Result(false, $"This listing does not offer {period} rentals.", null);

            var minUnits = Math.Max(1, price.MinUnits ?? 1);
            var maxUnits = Math.Min(RentalPlan.AbsoluteMaxUnits(period), price.MaxUnits ?? int.MaxValue);

            if (units < minUnits)
                return Result(false, $"The minimum for {period} rentals is {minUnits} {RentalPlan.UnitLabel(period, minUnits)}.", null);

            if (units > maxUnits)
                return Result(false, $"The maximum for {period} rentals is {maxUnits} {RentalPlan.UnitLabel(period, maxUnits)}.", null);

            var rental = Math.Round(price.Price * units, 2);
            var rate = _options.Value.CommissionRate;

            var quote = new PriceQuoteVM
            {
                Nights = nights,
                RentalType = period,
                Units = units,
                CheckOut = checkOut,
                BaseAmount = rental,
                SecurityDepositAmount = listing.SecurityDepositAmount,
                CommissionRate = rate,
                CommissionAmount = Math.Round(rental * rate, 2),
                TotalAmount = rental + listing.SecurityDepositAmount,
                Currency = listing.Currency
            };

            return Result(true, "", quote);
        }

        private static Task<(bool Success, string Message, PriceQuoteVM? Data)> Result(bool ok, string msg, PriceQuoteVM? data)
            => Task.FromResult((ok, msg, data));
    }
}
