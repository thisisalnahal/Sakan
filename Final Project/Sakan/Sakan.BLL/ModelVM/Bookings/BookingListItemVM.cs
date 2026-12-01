using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class BookingListItemVM
    {
        public int Id { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public BookingStatus Status { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}