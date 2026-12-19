using Microsoft.AspNetCore.SignalR;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.PL.Hubs;

namespace Sakan.PL.Services
{
    /// <summary>
    /// The SignalR side of live messaging.
    /// Messages go to the booking's group (everybody in that conversation); counters go to one
    /// user with Clients.User, which SignalR resolves from the NameIdentifier claim and delivers to
    /// that user's own connections only.
    /// </summary>
    public class SignalRChatPublisher : IChatEventPublisher
    {
        /// <summary>Event name: a new message in the thread.</summary>
        public const string MessageReceived = "MessageReceived";

        /// <summary>Event name: new counters for one conversation, for one user.</summary>
        public const string ConversationUpdated = "ConversationUpdated";

        private readonly IHubContext<ChatHub> _hub;
        private readonly ILogger<SignalRChatPublisher> _logger;

        public SignalRChatPublisher(IHubContext<ChatHub> hub, ILogger<SignalRChatPublisher> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public async Task PublishMessageAsync(int bookingId, MessageItemVM message)
        {
            try
            {
                await _hub.Clients.Group(ChatHub.GroupName(bookingId)).SendAsync(MessageReceived, message);
            }
            catch (Exception ex)
            {
                // The message is stored; the open pages will show it on their next refresh.
                _logger.LogWarning(ex, "Could not push message {MessageId} to booking {BookingId}", message.Id, bookingId);
            }
        }

        public async Task PublishConversationAsync(string userId, ConversationUpdateVM update)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            try
            {
                await _hub.Clients.User(userId).SendAsync(ConversationUpdated, update);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not push the counters of booking {BookingId} to user {UserId}", update.BookingId, userId);
            }
        }
    }
}
