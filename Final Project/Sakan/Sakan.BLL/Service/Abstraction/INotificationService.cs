using Sakan.BLL.ModelVM;
using Sakan.DAL.Enums.Notifications;

namespace Sakan.BLL.Service.Abstraction
{
    public interface INotificationService
    {
        /// <summary>
        /// Stores a notification for the user and pushes it live if they are online.
        /// Never throws: a notification problem must not break the business operation that raised it,
        /// so call this AFTER the operation's transaction has committed.
        /// </summary>
        Task Notify(string? userId, NotificationType type, string title, string message, string? link = null);

        /// <summary>Sends the same notification to every user in the Admin role.</summary>
        Task NotifyAdmins(NotificationType type, string title, string message, string? link = null);

        /// <summary>
        /// Stores a notification that stands for a whole conversation: while an unread notification of
        /// this type already points at the same link, it is refreshed (latest title, text and time)
        /// instead of adding another row, so a burst of messages leaves one entry rather than many.
        /// Same rules as <see cref="Notify"/>: never throws, and call it after the operation committed.
        /// </summary>
        Task NotifyOrRefresh(string? userId, NotificationType type, string title, string message, string? link = null);

        Task<int> GetUnreadCount(string userId);
        Task<List<NotificationVM>> GetRecent(string userId, int take = 8);
        Task<NotificationPageVM> GetPage(string userId, int page, int pageSize = 20);

        /// <summary>Marks one notification read and returns the link it points to.</summary>
        Task<(bool Found, string? Link)> MarkRead(string userId, int notificationId);
        Task MarkAllRead(string userId);
    }
}
