using Sakan.BLL.ModelVM.Profiles;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PricingService : IPricingService
    {
        public Task<(bool Success, string Message, PriceQuoteVM? Data)> Quote(int listingId, DateTime checkInDate, DateTime checkOutDate)
        {
            return Task.FromResult<(bool, string, PriceQuoteVM?)>((false, "Not implemented yet", null));
        }
    }
}