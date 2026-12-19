using Microsoft.AspNetCore.SignalR;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.PL.Hubs;

namespace Sakan.PL.Services
{
    public class SignalRNotificationPublisher : INotificationPublisher
    {
        private readonly IHubContext<NotificationHub> _hub;

        public SignalRNotificationPublisher(IHubContext<NotificationHub> hub) => _hub = hub;

        public Task PublishAsync(string userId, NotificationVM notification, int unreadCount)
            => _hub.Clients.User(userId).SendAsync("ReceiveNotification", notification, unreadCount);
    }
}
