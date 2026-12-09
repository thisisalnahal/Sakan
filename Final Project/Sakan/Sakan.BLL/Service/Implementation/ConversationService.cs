using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ConversationService : IConversationService
    {
        public Task<(bool Success, string Message, int? Data)> CreateForBooking(int bookingId)
        {
            return Task.FromResult<(bool, string, int?)>((false, "Not implemented yet", null));
        }
    }
}