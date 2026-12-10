using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class CreateBookingVM
    {
        public int ListingId { get; set; }

        [Required]
        public DateTime CheckInDate { get; set; }

        [Required]
        public DateTime CheckOutDate { get; set; }

        [Range(1, 50)]
        public int NumberOfGuests { get; set; } = 1;

        public int PaymentMethodId { get; set; }
    }
}