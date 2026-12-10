
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.ModelVM.Listings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IExploreService
    {
        Task<(bool Success, string Message, ExploreVM? Data)> Search(ExploreFilterVM filter);
        Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetFeatured(int count);

        
    }
}

