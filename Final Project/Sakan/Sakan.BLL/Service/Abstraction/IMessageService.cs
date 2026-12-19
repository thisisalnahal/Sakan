using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IMessageService
    {
        Task<int> GetUnreadCount(string userId);
        Task<(bool Success, string Message, List<ConversationCardVM>? Data)> GetConversations(string userId);
        Task<(bool Success, string Message, MessageThreadVM? Data)> GetThread(string userId, int bookingId);
        Task<(bool Success, string Message)> MarkRead(string userId, int bookingId);

        /// <summary>
        /// Stores the message and returns it as the thread shows it, so the page can append it
        /// without reloading. Notifications for the other party are raised here as well.
        /// </summary>
        Task<(bool Success, string Message, MessageItemVM? Data)> Send(string userId, int bookingId, string content);

        /// <summary>
        /// The counters a page needs to resync after a dropped connection: the navbar Messages
        /// badge, the bell badge and one entry per conversation for the inbox rows.
        /// </summary>
        Task<ConversationCountersVM> GetCounters(string userId);
    }
}