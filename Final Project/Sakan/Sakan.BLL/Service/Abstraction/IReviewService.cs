using Sakan.BLL.ModelVM.Trust;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IReviewService
    {

        (bool Success, string Message, List<ReviewListItemViewModel> Items, int TotalCount) GetUserReviews(
            int? rating, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 10);

        (bool Success, string Message, List<ReviewListItemViewModel> Items, int TotalCount) GetListingReviews(
            int? rating, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 10);
    }
}
