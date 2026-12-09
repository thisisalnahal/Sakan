using Sakan.BLL.ModelVM.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBookingPaymentsService
    {
        // null = booking not found OR the user is not a party / admin
        Task<BookingPaymentsVM?> GetAsync(int bookingId, string userId, bool isAdmin);
    }
}
