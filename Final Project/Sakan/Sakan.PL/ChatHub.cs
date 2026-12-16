using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sakan.PL.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        public static string GroupName(int bookingId) => $"booking-{bookingId}";

        public static string UserGroupName(string userId) => $"user-{userId}";

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;

            if (!string.IsNullOrWhiteSpace(userId))
                await Groups.AddToGroupAsync(Context.ConnectionId, UserGroupName(userId));

            await base.OnConnectedAsync();
        }

        public Task JoinBooking(int bookingId)
            => Groups.AddToGroupAsync(Context.ConnectionId, GroupName(bookingId));
    }
}