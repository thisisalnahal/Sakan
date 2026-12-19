using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sakan.PL.Hubs
{
    /// <summary>
    /// Server-to-client only. SignalR routes by the user's NameIdentifier claim, so the server
    /// can reach every open tab of a user with Clients.User(userId) and no group bookkeeping.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
    }
}
