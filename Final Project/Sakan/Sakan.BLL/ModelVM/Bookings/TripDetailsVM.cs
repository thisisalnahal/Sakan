namespace Sakan.BLL.ModelVM.Bookings
{
    public class TripDetailsVM
    {
        public BookingDetailsVM Booking { get; set; } = new();
        public bool CanCancel { get; set; }
        public decimal RefundPercentage { get; set; }
        public Sakan.BLL.ModelVM.Properties.ExactAddressVM? Address { get; set; }

    }
}