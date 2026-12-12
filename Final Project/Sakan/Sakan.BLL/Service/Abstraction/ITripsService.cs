using Sakan.BLL.ModelVM.Bookings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface ITripsService
    {
        (bool Success, string Message, List<BookingListItemVM> Data, int TotalCount) GetMyTrips(string guestId, int page, int pageSize);

        (bool Success, string Message, TripDetailsVM? Data) GetDetails(int bookingId, string guestId);

        (bool Success, string Message) Cancel(int bookingId, string guestId);
    }
}