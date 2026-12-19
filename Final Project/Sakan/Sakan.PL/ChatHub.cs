using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;

namespace Sakan.PL.Hubs
{
    /// <summary>
    /// Live messaging. One group per booking carries the messages; a connection may only join the
    /// group of a booking it takes part in, so a signed-in stranger cannot listen to somebody
    /// else's conversation.
    /// </summary>
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(ApplicationDbContext context, ILogger<ChatHub> logger)
        {
            _context = context;
            _logger = logger;
        }

        public static string GroupName(int bookingId) => $"booking-{bookingId}";

        /// <summary>
        /// Joins the caller to the booking's group. The participants are the booking's guest and
        /// the host of the listing it belongs to; anyone else is refused and the attempt is logged.
        /// Returns whether the caller was let in, so the page can stop waiting for live messages.
        /// </summary>
        public async Task<bool> JoinBooking(int bookingId)
        {
            var userId = Context.UserIdentifier;

            if (string.IsNullOrWhiteSpace(userId))
            {
                _logger.LogWarning("ChatHub: a connection with no user id asked to join booking {BookingId}", bookingId);
                return false;
            }

            if (bookingId <= 0)
            {
                _logger.LogWarning("ChatHub: user {UserId} asked to join the invalid booking id {BookingId}", userId, bookingId);
                return false;
            }

            var isParticipant = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.Id == bookingId)
                .Select(b => b.GuestId == userId || b.Listing.RentalUnit.Property.HostId == userId)
                .FirstOrDefaultAsync();

            if (!isParticipant)
            {
                _logger.LogWarning(
                    "ChatHub: refused JoinBooking for user {UserId} on booking {BookingId} (connection {ConnectionId}): not a participant of that booking",
                    userId, bookingId, Context.ConnectionId);
                return false;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(bookingId));
            return true;
        }

        /// <summary>
        /// "Is typing" ping. It only reaches the other side of the booking, because the only way
        /// into that group is JoinBooking above.
        /// </summary>
        public Task Typing(int bookingId)
          => Clients.OthersInGroup(GroupName(bookingId)).SendAsync("UserTyping", bookingId);

    }
}