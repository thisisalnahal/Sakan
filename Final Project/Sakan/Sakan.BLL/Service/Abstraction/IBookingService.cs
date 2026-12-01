using Sakan.BLL.ModelVM.Bookings;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBookingService
    {
        (bool Success, string Message, List<BookingListItemVM> Data, int TotalCount) Search(
            BookingStatus? status, string? guestId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize);

        (bool Success, string Message, BookingDetailsVM? Data) GetDetails(int id);
    }
}