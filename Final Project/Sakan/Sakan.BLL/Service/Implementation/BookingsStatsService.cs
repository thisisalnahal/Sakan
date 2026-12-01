using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingsStatsService : IBookingsStatsService
    {
        private readonly IBookingRepository _bookingRepo;
        private readonly IListingRepository _listingRepo;

        public BookingsStatsService(IBookingRepository bookingRepo, IListingRepository listingRepo)
        {
            _bookingRepo = bookingRepo;
            _listingRepo = listingRepo;
        }

        public List<StatItem> GetStats()
        {
            return new List<StatItem>
            {
                new StatItem { Label = "Total bookings", Value = CountBookings(null), Url = "/AdminBookings" },
                new StatItem { Label = "Pending bookings", Value = CountBookings(BookingStatus.Pending), Url = "/AdminBookings" },
                new StatItem { Label = "Confirmed bookings", Value = CountBookings(BookingStatus.Confirmed), Url = "/AdminBookings" },
                new StatItem { Label = "Published listings", Value = CountListings(ListingStatus.Published), Url = "/AdminListings" },
                new StatItem { Label = "Suspended listings", Value = CountListings(ListingStatus.Suspended), Url = "/AdminListings" }
            };
        }

        private string CountBookings(BookingStatus? status)
        {
            var result = _bookingRepo.Search(status, null, null, null, 1, 1);
            return result.Success ? result.TotalCount.ToString() : "-";
        }

        private string CountListings(ListingStatus status)
        {
            var result = _listingRepo.Search(status, null, 1, 1);
            return result.Success ? result.TotalCount.ToString() : "-";
        }
    }
}