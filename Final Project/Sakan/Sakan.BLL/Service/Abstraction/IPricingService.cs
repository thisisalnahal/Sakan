using Sakan.BLL.ModelVM.Profiles;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IPricingService
    {
        Task<(bool Success, string Message, PriceQuoteVM? Data)> Quote(int listingId, DateTime checkInDate, DateTime checkOutDate);
    }
}