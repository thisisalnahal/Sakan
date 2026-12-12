namespace Sakan.BLL.ModelVM.Bookings
{
    public class TripDetailsVM
    {
        public BookingDetailsVM Booking { get; set; } = new();
        public bool CanCancel { get; set; }
        public decimal RefundPercentage { get; set; }
    }
}