using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;

namespace Sakan.BLL.Service.Implementation
{
    internal class MessageService : IMessageService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConversationService _conversations;
        private readonly IAddressService _address;
        private readonly INotificationService _notifications;
        private readonly IChatEventPublisher _chat;

        public MessageService(ApplicationDbContext context, IConversationService conversations, IAddressService address,
            INotificationService notifications, IChatEventPublisher chat)
        {
            _context = context;
            _conversations = conversations;
            _address = address;
            _notifications = notifications;
            _chat = chat;
        }

        public Task<int> GetUnreadCount(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Task.FromResult(0);

            return _context.Messages.CountAsync(m => !m.IsRead
                && m.SenderId != userId
                && (m.Conversation.Booking.GuestId == userId
                    || m.Conversation.Booking.Listing.RentalUnit.Property.HostId == userId));
        }

        public async Task<(bool Success, string Message, List<ConversationCardVM>? Data)> GetConversations(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User id is required", null);

            var conversations = await _context.Conversations
                .AsNoTracking()
                .Include(c => c.Messages)
                .Include(c => c.Booking).ThenInclude(b => b.Guest)
                .Include(c => c.Booking).ThenInclude(b => b.Listing)
                    .ThenInclude(l => l.RentalUnit)
                    .ThenInclude(u => u.Property)
                    .ThenInclude(p => p.Host)
                .Where(c => c.Booking.GuestId == userId
                         || c.Booking.Listing.RentalUnit.Property.HostId == userId)
                .ToListAsync();

            var items = conversations
                .Select(c =>
                {
                    var isHost = c.Booking.Listing.RentalUnit.Property.HostId == userId;
                    var other = isHost ? c.Booking.Guest : c.Booking.Listing.RentalUnit.Property.Host;
                    var last = c.Messages.OrderByDescending(m => m.SentAt).FirstOrDefault();

                    return new ConversationCardVM
                    {
                        BookingId = c.BookingId,
                        IsHost = isHost,
                        BookingStatus = c.Booking.Status,
                        ListingTitle = c.Booking.Listing.Title,
                        OtherPartyName = NameOf(other),
                        LastMessage = last?.Content,
                        LastMessageAt = last?.SentAt,
                        LastMessageAtDisplay = EgyptTime.Format(last?.SentAt),
                        UnreadCount = c.Messages.Count(m => !m.IsRead && m.SenderId != userId)
                    };
                })
                .OrderByDescending(i => i.LastMessageAt ?? DateTime.MinValue)
                .ToList();

            return (true, "OK", items);
        }

        public async Task<(bool Success, string Message, MessageThreadVM? Data)> GetThread(string userId, int bookingId)
        {
            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.Host)
                .Include(b => b.Conversation).ThenInclude(c => c.Messages)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return (false, "Booking not found", null);

            var isHost = booking.Listing.RentalUnit.Property.HostId == userId;
            if (booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking", null);

            var other = isHost ? booking.Guest : booking.Listing.RentalUnit.Property.Host;

            var vm = new MessageThreadVM
            {
                BookingId = booking.Id,
                IsHost = isHost,
                BookingStatus = booking.Status,
                ListingTitle = booking.Listing.Title,
                OtherPartyName = NameOf(other),
                Messages = (booking.Conversation?.Messages ?? new List<Message>())
                    .OrderBy(m => m.SentAt)
                    .ThenBy(m => m.Id)
                    .Select(m => new MessageItemVM
                    {
                        Id = m.Id,
                        BookingId = booking.Id,
                        SenderId = m.SenderId,
                        SenderName = m.SenderId == userId ? "You" : NameOf(other),
                        Content = m.Content,
                        SentAt = m.SentAt,
                        SentAtDisplay = EgyptTime.Format(m.SentAt),
                        IsMine = m.SenderId == userId
                    })
                    .ToList()
            };

            if (CanSeeExactAddress(booking.Status))
            {
                var (ok, _, address) = _address.GetExactAddress(booking.Listing.RentalUnit.PropertyId);
                if (ok && address != null)
                    vm.ExactAddress = FormatAddress(address);
            }

            return (true, "OK", vm);
        }

        public async Task<(bool Success, string Message)> MarkRead(string userId, int bookingId)
        {
            var conversation = await _context.Conversations
                .Include(c => c.Booking).ThenInclude(b => b.Listing)
                    .ThenInclude(l => l.RentalUnit)
                    .ThenInclude(u => u.Property)
                .FirstOrDefaultAsync(c => c.BookingId == bookingId);

            if (conversation == null)
                return (true, "OK");

            var isHost = conversation.Booking.Listing.RentalUnit.Property.HostId == userId;
            if (conversation.Booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking");

            // Opening the conversation also clears its "new message" bell notification.
            var threadLink = ThreadLink(bookingId);
            var now = DateTime.UtcNow;
            await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead && n.Link == threadLink)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, now));

            var unread = await _context.Messages
                .Where(m => m.ConversationId == conversation.Id && !m.IsRead && m.SenderId != userId)
                .ToListAsync();

            if (unread.Count > 0)
            {
                foreach (var m in unread)
                    m.IsRead = true;

                await _context.SaveChangesAsync();
            }

            // Opening the conversation clears it everywhere the reader has a tab open: the inbox
            // row, the navbar badge and the bell drop without a reload.
            await PublishConversationAsync(bookingId, userId);

            return (true, "OK");
        }

        public async Task<(bool Success, string Message, MessageItemVM? Data)> Send(string userId, int bookingId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return (false, "Write a message first", null);

            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.Host)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return (false, "Booking not found", null);

            var isHost = booking.Listing.RentalUnit.Property.HostId == userId;
            if (booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking", null);

            if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn))
                return (false, "Messaging is closed because this booking has ended.", null);

            var (created, message, conversationId) = await _conversations.CreateForBooking(bookingId);
            if (!created || !conversationId.HasValue)
                return (false, message, null);

            var sent = new Message
            {
                ConversationId = conversationId.Value,
                SenderId = userId,
                Content = content.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.Messages.Add(sent);

            await _context.SaveChangesAsync();

            await NotifyOtherParty(booking, isHost, conversationId.Value, content);

            var item = new MessageItemVM
            {
                Id = sent.Id,
                BookingId = bookingId,
                SenderId = userId,
                SenderName = "You",
                Content = sent.Content,
                SentAt = sent.SentAt,
                SentAtDisplay = EgyptTime.Format(sent.SentAt),
                IsMine = true
            };

            await PublishMessageAsync(booking, isHost, item);

            return (true, "Sent", item);
        }

        /// <summary>
        /// Tells the open pages. The message goes to the booking's group (both sides); the counters
        /// go to each participant separately, because the unread numbers differ per reader.
        /// </summary>
        private async Task PublishMessageAsync(Booking booking, bool isHost, MessageItemVM item)
        {
            // The pushed copy is the same for every reader, so it carries the sender's own name and
            // id and leaves "mine" to the page.
            var pushed = new MessageItemVM
            {
                Id = item.Id,
                BookingId = item.BookingId,
                SenderId = item.SenderId,
                SenderName = isHost
                    ? NameOf(booking.Listing.RentalUnit.Property.Host)
                    : NameOf(booking.Guest),
                Content = item.Content,
                SentAt = item.SentAt,
                SentAtDisplay = item.SentAtDisplay,
                IsMine = false
            };

            await _chat.PublishMessageAsync(item.BookingId, pushed);

            var recipientId = isHost ? booking.GuestId : booking.Listing.RentalUnit.Property.HostId;
            await PublishConversationAsync(item.BookingId, recipientId);   // the other party's tabs
            await PublishConversationAsync(item.BookingId, item.SenderId); // the sender's other tabs
        }

        /// <summary>One user's current counters for one conversation, read from the database.</summary>
        private async Task PublishConversationAsync(int bookingId, string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            await _chat.PublishConversationAsync(userId, await BuildUpdateAsync(bookingId, userId));
        }

        private async Task<ConversationUpdateVM> BuildUpdateAsync(int bookingId, string userId)
        {
            var last = await _context.Messages
                .AsNoTracking()
                .Where(m => m.Conversation.BookingId == bookingId)
                .OrderByDescending(m => m.SentAt)
                .ThenByDescending(m => m.Id)
                .Select(m => new { m.Content, m.SentAt })
                .FirstOrDefaultAsync();

            return new ConversationUpdateVM
            {
                BookingId = bookingId,
                LastMessage = last?.Content ?? string.Empty,
                LastMessageAtDisplay = EgyptTime.Format(last?.SentAt),
                ConversationUnread = await _context.Messages
                    .AsNoTracking()
                    .CountAsync(m => m.Conversation.BookingId == bookingId && !m.IsRead && m.SenderId != userId),
                TotalUnread = await GetUnreadCount(userId),
                BellUnread = await _notifications.GetUnreadCount(userId)
            };
        }

        public async Task<ConversationCountersVM> GetCounters(string userId)
        {
            var counters = new ConversationCountersVM();
            if (string.IsNullOrWhiteSpace(userId))
                return counters;

            var (ok, _, conversations) = await GetConversations(userId);
            if (!ok || conversations == null)
                return counters;

            counters.TotalUnread = await GetUnreadCount(userId);
            counters.BellUnread = await _notifications.GetUnreadCount(userId);
            counters.Conversations = conversations
                .Select(c => new ConversationUpdateVM
                {
                    BookingId = c.BookingId,
                    LastMessage = c.LastMessage ?? string.Empty,
                    LastMessageAtDisplay = c.LastMessageAtDisplay,
                    ConversationUnread = c.UnreadCount,
                    TotalUnread = counters.TotalUnread,
                    BellUnread = counters.BellUnread
                })
                .ToList();

            return counters;
        }

        /// <summary>
        /// One bell entry per conversation until it is read: the entry is refreshed with the latest
        /// text, time and unread count instead of adding a row for every message in a burst.
        /// </summary>
        private async Task NotifyOtherParty(Booking booking, bool isHost, int conversationId, string content)
        {
            var recipientId = isHost ? booking.GuestId : booking.Listing.RentalUnit.Property.HostId;
            if (string.IsNullOrWhiteSpace(recipientId))
                return;

            var unread = await _context.Messages.CountAsync(m => m.ConversationId == conversationId
                && !m.IsRead
                && m.SenderId != recipientId);

            var sender = isHost ? booking.Listing.RentalUnit.Property.Host : booking.Guest;
            var senderName = NameOf(sender);
            var preview = Preview(content);
            var listing = booking.Listing.Title;

            var title = unread > 1 ? $"{unread} new messages" : "New message";
            var body = string.IsNullOrWhiteSpace(senderName)
                ? $"You have a new message about \"{listing}\" (booking #{booking.Id}): {preview}"
                : $"{senderName} about \"{listing}\": {preview}";

            await _notifications.NotifyOrRefresh(recipientId, NotificationType.NewMessage, title, body, ThreadLink(booking.Id));
        }

        private static string ThreadLink(int bookingId) => $"/Messages/Thread/{bookingId}";

        // The bell shows a preview, not the whole message.
        private const int PreviewLength = 120;

        private static string Preview(string content)
        {
            var text = content.Trim();
            return text.Length <= PreviewLength ? text : text[..(PreviewLength - 1)] + "…";
        }

        private static bool CanSeeExactAddress(BookingStatus status)
            => status == BookingStatus.Confirmed
            || status == BookingStatus.CheckedIn
            || status == BookingStatus.Completed;

        private static string NameOf(ApplicationUser? user)
        {
            if (user == null) return string.Empty;
            return string.IsNullOrWhiteSpace(user.DisplayName) ? user.FullName : user.DisplayName;
        }

        private static string FormatAddress(ExactAddressVM address)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(address.Street))
                parts.Add(address.BuildingNumber + " " + address.Street);
            if (!string.IsNullOrWhiteSpace(address.District)) parts.Add(address.District);
            if (!string.IsNullOrWhiteSpace(address.City)) parts.Add(address.City);
            if (!string.IsNullOrWhiteSpace(address.Governorate)) parts.Add(address.Governorate);
            if (!string.IsNullOrWhiteSpace(address.ApartmentNumber)) parts.Add("Apt " + address.ApartmentNumber);
            return string.Join(", ", parts);
        }
    }
}
