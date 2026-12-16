using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sakan.PL.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        public static string GroupName(int bookingId) => $"booking-{bookingId}";

        public Task JoinBooking(int bookingId)
            => Groups.AddToGroupAsync(Context.ConnectionId, GroupName(bookingId));
    }
}