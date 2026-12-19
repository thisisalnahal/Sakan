using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IFavoriteRepository
    {
        (bool Success, string Message, List<int> Data) GetListingIds(string userId);

        (bool Success, string Message, bool Data) Toggle(string userId, int listingId);

        (bool Success, string Message, List<Favorite> Data) GetForUser(string userId);
    }
}
