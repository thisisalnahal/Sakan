using Sakan.BLL.ModelVM.Bookings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBookingCommandService
    {
        Task<(bool Success, string Message, int? Data)> Create(string guestId, CreateBookingVM model);
    }
}