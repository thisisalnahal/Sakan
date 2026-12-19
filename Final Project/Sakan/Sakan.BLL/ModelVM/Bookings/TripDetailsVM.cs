namespace Sakan.BLL.ModelVM.Bookings
{
    public class TripDetailsVM
    {
        public BookingDetailsVM Booking { get; set; } = new();
        public bool CanCancel { get; set; }

        // Null when no cancellation policy applies to the booking, so the view can say that
        // instead of showing a 0% refund that was never calculated.
        public decimal? RefundPercentage { get; set; }

        public Sakan.BLL.ModelVM.Properties.ExactAddressVM? Address { get; set; }

        // False until the booking is Confirmed/CheckedIn/Completed; Address then holds the area only.
        public bool ShowExactAddress { get; set; }

    }
}
