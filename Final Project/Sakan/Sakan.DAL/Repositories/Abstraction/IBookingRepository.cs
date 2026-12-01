using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IBookingRepository
    {
        (bool Success, string Message, Booking? Data) GetById(int id);

        // Booking with Listing, Guest and StatusHistory (ordered by date)
        (bool Success, string Message, Booking? Data) GetDetails(int id);

        (bool Success, string Message, List<Booking> Data, int TotalCount) Search(
            BookingStatus? status, string? guestId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize);

        // True if an active booking overlaps [startUtc, endUtc) on this unit
        (bool Success, string Message, bool Data) HasConflict(int rentalUnitId, DateTime startUtc, DateTime endUtc);

        (bool Success, string Message) Add(Booking booking);
    }
}