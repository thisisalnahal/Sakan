using Sakan.DAL.Enums.Notifications;

namespace Sakan.DAL.Entities
{
    public class Notification
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public NotificationType Type { get; set; }
        public string Title { get; set; } = null!;
        public string Message { get; set; } = null!;

        /// <summary>A local path the notification opens, e.g. /Trips/Details/5.</summary>
        public string? Link { get; set; }

        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
    }
}
