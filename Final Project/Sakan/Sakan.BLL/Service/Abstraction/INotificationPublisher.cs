using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    /// <summary>
    /// Pushes a notification to a user's open browser tabs. The BLL only knows this interface;
    /// the web project implements it with SignalR.
    /// </summary>
    public interface INotificationPublisher
    {
        Task PublishAsync(string userId, NotificationVM notification, int unreadCount);
    }
}
