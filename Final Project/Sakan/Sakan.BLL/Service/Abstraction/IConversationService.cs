namespace Sakan.BLL.Service.Abstraction
{
    public interface IConversationService
    {
        Task<(bool Success, string Message, int? Data)> CreateForBooking(int bookingId);
    }
}
