using System.ComponentModel.DataAnnotations;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class CreateBookingVM
    {
        public int ListingId { get; set; }

        public PricingPeriod RentalType { get; set; } = PricingPeriod.Daily;

        [Range(1, 366)]
        public int Units { get; set; } = 1;

        [Required]
        public DateTime CheckInDate { get; set; }

        // Computed on the server from RentalType, CheckInDate and Units.
        public DateTime CheckOutDate { get; set; }

        [Range(1, 50)]
        public int NumberOfGuests { get; set; } = 1;

        public int PaymentMethodId { get; set; }
    }
}
