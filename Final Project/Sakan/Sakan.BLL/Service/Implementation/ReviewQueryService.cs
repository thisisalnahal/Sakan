using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReviewQueryService : IReviewQueryService
    {
        private readonly ApplicationDbContext _db;

        public ReviewQueryService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<(bool Success, string Message, RatingVM? Data)> GetUserRating(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User id is required", null);

            var ratings = await _db.UserReviews
                .AsNoTracking()
                .Where(r => r.RevieweeId == userId)
                .Select(r => r.Rating)
                .ToListAsync();

            return ratings.Count == 0
                ? (true, "", new RatingVM { Average = null, Count = 0 })
                : (true, "", new RatingVM
                {
                    Average = ratings.Average(),
                    Count = ratings.Count
                });
        }

        public async Task<(bool Success, string Message, RatingVM? Data)> GetListingRating(int listingId)
        {
            if (listingId <= 0)
                return (false, "Listing id is required", null);

            var ratings = await _db.ListingReviews
                .AsNoTracking()
                .Where(r => r.Booking.ListingId == listingId)
                .Select(r => r.Rating)
                .ToListAsync();

            return ratings.Count == 0
                ? (true, "", new RatingVM { Average = null, Count = 0 })
                : (true, "", new RatingVM
                {
                    Average = ratings.Average(),
                    Count = ratings.Count
                });
        }
    }
}
