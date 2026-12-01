using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Dispute;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class TrustStatsService : ITrustStatsService
    {
        private readonly IDisputeRepository _disputeRepo;
        private readonly IUserReviewRepository _userReviewRepo;
        private readonly IListingReviewRepository _listingReviewRepo;

        public TrustStatsService(
            IDisputeRepository disputeRepo,
            IUserReviewRepository userReviewRepo,
            IListingReviewRepository listingReviewRepo)
        {
            _disputeRepo = disputeRepo;
            _userReviewRepo = userReviewRepo;
            _listingReviewRepo = listingReviewRepo;
        }

        public List<StatItem> GetStats()
        {
            return new List<StatItem>
            {
                new() { Label = "Open disputes", Value = DisputeCount(DisputeStatus.Open), Url = "/AdminDisputes?status=Open" },
                new() { Label = "Disputes under review", Value = DisputeCount(DisputeStatus.UnderReview), Url = "/AdminDisputes?status=UnderReview" },
                new() { Label = "Resolved disputes", Value = DisputeCount(DisputeStatus.Resolved), Url = "/AdminDisputes?status=Resolved" },
                new() { Label = "User reviews", Value = UserReviewCount(), Url = "/AdminReviews/UserReviews" },
                new() { Label = "Listing reviews", Value = ListingReviewCount(), Url = "/AdminReviews/ListingReviews" }
            };
        }

        private string DisputeCount(DisputeStatus status)
        {
            var (hasError, _, _, total) = _disputeRepo.GetPaged(status, null, 1, 1);
            return hasError ? "-" : total.ToString("N0");
        }

        private string UserReviewCount()
        {
            var (hasError, _, _, total) = _userReviewRepo.GetPaged(null, null, null, 1, 1);
            return hasError ? "-" : total.ToString("N0");
        }

        private string ListingReviewCount()
        {
            var (hasError, _, _, total) = _listingReviewRepo.GetPaged(null, null, null, 1, 1);
            return hasError ? "-" : total.ToString("N0");
        }
    }
}
