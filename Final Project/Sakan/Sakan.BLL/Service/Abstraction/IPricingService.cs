using Sakan.BLL.ModelVM.Profiles;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IPricingService
    {
        Task<(bool Success, string Message, PriceQuoteVM? Data)> Quote(int listingId, DateTime checkInDate, DateTime checkOutDate);

        Task<(bool Success, string Message, PriceQuoteVM? Data)> QuotePlan(int listingId, PricingPeriod period, DateTime checkInDate, int units);
    }
}
