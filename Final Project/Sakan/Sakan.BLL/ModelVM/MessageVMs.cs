using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.ModelVM
{
    public class ConversationCardVM
    {
        public int BookingId { get; set; }
        public bool IsHost { get; set; }
        public BookingStatus BookingStatus { get; set; }
        public bool IsOpen => BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn;
        public string ListingTitle { get; set; } = string.Empty;
        public string OtherPartyName { get; set; } = string.Empty;
        public string? LastMessage { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public int UnreadCount { get; set; }

        /// <summary>
        /// The time already formatted in Egypt time, so the inbox row that the live script rewrites
        /// reads exactly like the ones the server rendered.
        /// </summary>
        public string LastMessageAtDisplay { get; set; } = string.Empty;
    }

    public class MessageItemVM
    {
        public int Id { get; set; }
        public int BookingId { get; set; }

        /// <summary>The sender's id. A pushed message is the same for both sides, so the page decides "mine" from this.</summary>
        public string SenderId { get; set; } = string.Empty;

        /// <summary>The sender's own name. A page shows "You" instead when the message is its reader's.</summary>
        public string SenderName { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }

        /// <summary>Only meaningful in a per-viewer answer (the thread and its items). A pushed message sets it to false.</summary>
        public bool IsMine { get; set; }

        /// <summary>
        /// The time already formatted in Egypt time, so a message appended by the live script reads
        /// exactly like the ones the server rendered.
        /// </summary>
        public string SentAtDisplay { get; set; } = string.Empty;
    }

    /// <summary>
    /// The counters of one conversation for one user, pushed to that user's tabs when something
    /// changes so the inbox row, the navbar Messages badge and the bell follow without a reload.
    /// </summary>
    public class ConversationUpdateVM
    {
        public int BookingId { get; set; }
        public string LastMessage { get; set; } = string.Empty;
        public string LastMessageAtDisplay { get; set; } = string.Empty;

        /// <summary>Unread messages in this conversation for the user who receives the update.</summary>
        public int ConversationUnread { get; set; }

        /// <summary>Unread messages in every conversation of that user: the navbar Messages badge.</summary>
        public int TotalUnread { get; set; }

        /// <summary>Unread notifications of that user: the bell badge.</summary>
        public int BellUnread { get; set; }
    }

    /// <summary>
    /// Everything a page needs to resync after a dropped connection: the two badges and one entry
    /// per conversation, with the same shape a live update has.
    /// </summary>
    public class ConversationCountersVM
    {
        public int TotalUnread { get; set; }
        public int BellUnread { get; set; }
        public List<ConversationUpdateVM> Conversations { get; set; } = new();
    }

    public class MessageThreadVM
    {
        public int BookingId { get; set; }
        public bool IsHost { get; set; }
        public BookingStatus BookingStatus { get; set; }
        public bool IsOpen => BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn;
        public string ListingTitle { get; set; } = string.Empty;
        public string OtherPartyName { get; set; } = string.Empty;
        public string? ExactAddress { get; set; }
        public List<MessageItemVM> Messages { get; set; } = new();
    }
}
