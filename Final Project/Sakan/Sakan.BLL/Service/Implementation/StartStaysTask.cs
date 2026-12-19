using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class StartStaysTask : IMaintenanceTask
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;
        private readonly INotificationService _notifications;

        public StartStaysTask(ApplicationDbContext db, ITransactionManager transactions, BookingStateMachine states,
            INotificationService notifications)
        {
            _db = db; _transactions = transactions; _states = states; _notifications = notifications;
        }

        public string Name => "StartStays";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var ids = _db.Bookings.AsNoTracking()
                .Where(b => b.Status == BookingStatus.Confirmed && b.CheckIn <= now)
                .Select(b => b.Id).ToList();

            var processed = 0;
            var failed = 0;
            foreach (var id in ids)
            {
                using var tx = _transactions.Begin();
                try
                {
                    var transition = _states.Transition(id, BookingStatus.CheckedIn, null, "Stay automatically started");
                    if (!transition.Success) { tx.Rollback(); failed++; continue; }
                    tx.Commit(); processed++;
                }
                catch (Exception)
                {
                    tx.Rollback();
                    failed++;
                    continue;
                }

                NotifyStarted(id);
            }
            return (failed == 0, $"Started {processed} stay(s), {failed} failed.");
        }

        private void NotifyStarted(int bookingId)
        {
            try
            {
                var parties = BookingParties.FindAsync(_db, bookingId).GetAwaiter().GetResult();
                if (parties == null)
                    return;

                _notifications.Notify(parties.GuestId, NotificationType.StayStarted,
                    "Your stay has started",
                    $"Check-in time has arrived for \"{parties.ListingTitle}\" (booking #{bookingId}). Enjoy your stay!",
                    $"/Trips/Details/{bookingId}").GetAwaiter().GetResult();

                _notifications.Notify(parties.HostId, NotificationType.StayStarted,
                    "Guest stay started",
                    $"The stay for booking #{bookingId} at \"{parties.ListingTitle}\" has started.",
                    $"/HostBookings/Details/{bookingId}").GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }
        }
    }
}
