using Sakan.BLL.ModelVM.Listings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IExploreService
    {
        Task<(bool Success, string Message, List<ListingCardVM> Data)> GetFeatured(int count);
    }
}
