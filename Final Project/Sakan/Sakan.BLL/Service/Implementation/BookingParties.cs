using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;

namespace Sakan.BLL.Service.Implementation
{
    internal sealed record BookingPartiesInfo(string GuestId, string HostId, string ListingTitle);

    /// <summary>Who is on the two sides of a booking, so a notification can reach both.</summary>
    internal static class BookingParties
    {
        public static Task<BookingPartiesInfo?> FindAsync(ApplicationDbContext db, int bookingId)
            => db.Bookings
                .AsNoTracking()
                .Where(b => b.Id == bookingId)
                .Select(b => new BookingPartiesInfo(
                    b.GuestId,
                    b.Listing.RentalUnit.Property.HostId,
                    b.Listing.Title))
                .FirstOrDefaultAsync();
    }
}
