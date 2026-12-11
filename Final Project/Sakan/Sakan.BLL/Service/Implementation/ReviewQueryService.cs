using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReviewQueryService : IReviewQueryService
    {
        private readonly ApplicationDbContext _context;

        public ReviewQueryService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, RatingVM? Data)> GetUserRating(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User id is required", null);

            var ratings = await _context.UserReviews
                .AsNoTracking()
                .Where(r => r.RevieweeId == userId)
                .Select(r => r.Rating)
                .ToListAsync();

            return (true, "OK", Build(ratings));
        }

        public async Task<(bool Success, string Message, RatingVM? Data)> GetListingRating(int listingId)
        {
            if (listingId <= 0)
                return (false, "Listing id is required", null);

            var ratings = await _context.ListingReviews
                .AsNoTracking()
                .Where(r => r.Booking.ListingId == listingId)
                .Select(r => r.Rating)
                .ToListAsync();

            return (true, "OK", Build(ratings));
        }

        private static RatingVM Build(List<int> ratings)
        {
            return new RatingVM
            {
                Count = ratings.Count,
                Average = ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1)
            };
        }
    }
}