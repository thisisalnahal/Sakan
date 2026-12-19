using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.ModelVM.Listings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IExploreService
    {
        Task<(bool Success, string Message, ExploreVM? Data)> Search(ExploreFilterVM filter);
        Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetFeatured(int count);

        // The most recently published places, skipping the given listings (used by the home page).
        Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetLatest(int count, IEnumerable<int> excludeListingIds);

        // Governorates that really have bookable places right now.
        List<string> GetAvailableGovernorates();
    }
}
