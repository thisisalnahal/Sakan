using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReviewService : IReviewService
    {
        private readonly IUserReviewRepository _userReviewRepo;
        private readonly IListingReviewRepository _listingReviewRepo;

        public ReviewService(IUserReviewRepository userReviewRepo, IListingReviewRepository listingReviewRepo)
        {
            _userReviewRepo = userReviewRepo;
            _listingReviewRepo = listingReviewRepo;
        }

        public (bool Success, string Message, List<ReviewListItemViewModel> Items, int TotalCount) GetUserReviews(
            int? rating, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var (hasError, message, reviews, total) = _userReviewRepo.GetPaged(
                rating, FromUtc(fromDate), ToUtcExclusive(toDate), page, pageSize);

            if (hasError || reviews == null)
                return (false, message ?? "Could not load user reviews", new List<ReviewListItemViewModel>(), 0);

            var items = reviews
                .Select(r => new ReviewListItemViewModel
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    ReviewerName = NameOf(r.Reviewer),
                    RevieweeName = NameOf(r.Reviewee)
                })
                .ToList();

            return (true, "OK", items, total);
        }

        public (bool Success, string Message, List<ReviewListItemViewModel> Items, int TotalCount) GetListingReviews(
            int? rating, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var (hasError, message, reviews, total) = _listingReviewRepo.GetPaged(
                rating, FromUtc(fromDate), ToUtcExclusive(toDate), page, pageSize);

            if (hasError || reviews == null)
                return (false, message ?? "Could not load listing reviews", new List<ReviewListItemViewModel>(), 0);

            var items = reviews
                .Select(r => new ReviewListItemViewModel
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    ListingTitle = r.Booking?.Listing?.Title
                })
                .ToList();

            return (true, "OK", items, total);
        }

        private static DateTime? FromUtc(DateTime? fromDate)
            => fromDate.HasValue ? fromDate.Value.Date : (DateTime?)null;


        private static DateTime? ToUtcExclusive(DateTime? toDate)
            => toDate.HasValue ? toDate.Value.Date.AddDays(1) : (DateTime?)null;

        private static string NameOf(ApplicationUser? user)
        {
            if (user == null) return string.Empty;
            return string.IsNullOrWhiteSpace(user.DisplayName) ? user.FullName : user.DisplayName;
        }
    }
}
