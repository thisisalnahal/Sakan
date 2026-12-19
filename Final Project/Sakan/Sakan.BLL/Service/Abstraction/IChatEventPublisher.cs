using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    /// <summary>
    /// Pushes chat changes to the tabs that are open. The BLL knows only this interface; the web
    /// project implements it with SignalR, the same way <see cref="INotificationPublisher"/> is
    /// implemented for the bell.
    /// An implementation must never throw: a live update is best effort and must not break the
    /// operation that produced it.
    /// </summary>
    public interface IChatEventPublisher
    {
        /// <summary>
        /// Sends the new message to the tabs that joined the booking's group: the other party's
        /// open thread, and the sender's other tabs.
        /// </summary>
        Task PublishMessageAsync(int bookingId, MessageItemVM message);

        /// <summary>
        /// Sends one user the new counters for a conversation: the inbox row, the navbar Messages
        /// badge and the bell. Only that user's own connections receive it.
        /// </summary>
        Task PublishConversationAsync(string userId, ConversationUpdateVM update);
    }
}
