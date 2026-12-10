using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReviewQueryService : IReviewQueryService
    {
        public Task<(bool Success, string Message, RatingVM? Data)> GetUserRating(string userId)
        {
            return Task.FromResult<(bool, string, RatingVM?)>((false, "Not implemented yet", null));
        }

        public Task<(bool Success, string Message, RatingVM? Data)> GetListingRating(int listingId)
        {
            return Task.FromResult<(bool, string, RatingVM?)>((false, "Not implemented yet", null));
        }
    }
}