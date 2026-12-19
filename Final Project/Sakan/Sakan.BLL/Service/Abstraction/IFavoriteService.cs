using Sakan.BLL.ModelVM.Listings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IFavoriteService
    {
        (bool Success, string Message, HashSet<int>? Data) GetFavoriteIds(string userId);

        (bool Success, string Message, bool Data) Toggle(string userId, int listingId);

        Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetWishlist(string userId);
    }
}
