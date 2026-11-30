using Sakan.BLL.ModelVM.Bookings;
using Sakan.DAL.Enums.Listing;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IListingService
    {
        (bool Success, string Message, List<ListingListItemVM> Data, int TotalCount) Search(
            ListingStatus? status, string? term, int page, int pageSize);

        (bool Success, string Message, ListingDetailsVM? Data) GetDetails(int id);

        (bool Success, string Message) Suspend(int id, string reason, string adminId);

        (bool Success, string Message) Unsuspend(int id, string reason, string adminId);
    }
}