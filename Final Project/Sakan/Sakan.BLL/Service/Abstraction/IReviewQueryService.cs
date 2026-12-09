using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IReviewQueryService
    {
        Task<(bool Success, string Message, RatingVM? Data)> GetUserRating(string userId);
        Task<(bool Success, string Message, RatingVM? Data)> GetListingRating(int listingId);
    }
}