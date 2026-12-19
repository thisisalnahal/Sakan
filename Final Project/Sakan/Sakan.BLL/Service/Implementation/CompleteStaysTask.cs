using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class CompleteStaysTask : IMaintenanceTask
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;
        private readonly INotificationService _notifications;

        public CompleteStaysTask(ApplicationDbContext db, ITransactionManager transactions, BookingStateMachine states,
            INotificationService notifications)
        {
            _db = db; _transactions = transactions; _states = states; _notifications = notifications;
        }

        public string Name => "CompleteStays";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var ids = _db.Bookings.AsNoTracking()
                .Where(b => b.Status == BookingStatus.CheckedIn && b.CheckOut <= now)
                .Select(b => b.Id).ToList();

            var processed = 0;
            var failed = 0;
            foreach (var id in ids)
            {
                using var tx = _transactions.Begin();
                try
                {
                    var transition = _states.Transition(id, BookingStatus.Completed, null, "Stay automatically completed");
                    if (!transition.Success) { tx.Rollback(); failed++; continue; }
                    tx.Commit(); processed++;
                }
                catch (Exception)
                {
                    tx.Rollback();
                    failed++;
                    continue;
                }

                NotifyCompleted(id);
            }
            return (failed == 0, $"Completed {processed} stay(s), {failed} failed.");
        }

        private void NotifyCompleted(int bookingId)
        {
            try
            {
                var parties = BookingParties.FindAsync(_db, bookingId).GetAwaiter().GetResult();
                if (parties == null)
                    return;

                _notifications.Notify(parties.GuestId, NotificationType.StayCompleted,
                    "Your stay is complete",
                    $"Your stay at \"{parties.ListingTitle}\" has ended. Tell us how it went and rate your host.",
                    $"/Trips/Details/{bookingId}").GetAwaiter().GetResult();

                _notifications.Notify(parties.HostId, NotificationType.StayCompleted,
                    "Stay completed",
                    $"Booking #{bookingId} at \"{parties.ListingTitle}\" is complete. Your payout is released once the issue window closes.",
                    $"/HostBookings/Details/{bookingId}").GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }
        }
    }
}
