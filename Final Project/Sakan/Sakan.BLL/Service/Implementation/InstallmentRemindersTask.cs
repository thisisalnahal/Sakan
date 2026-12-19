using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Helper;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;

namespace Sakan.BLL.Service.Implementation
{
    /// <summary>
    /// Tells a guest, about a day ahead, that an installment is about to be charged
    /// so they can make sure the payment method has enough funds.
    /// </summary>
    internal class InstallmentRemindersTask : IMaintenanceTask
    {
        private const int ReminderWindowHours = 24;

        private readonly ApplicationDbContext _db;
        private readonly INotificationService _notifications;

        public InstallmentRemindersTask(ApplicationDbContext db, INotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        public string Name => "InstallmentReminders";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var until = now.AddHours(ReminderWindowHours);

            // Installments already due are charged (or chased) by ProcessBookingInstallmentsTask.
            var upcoming = _db.BookingInstallments
                .AsNoTracking()
                .Where(i => i.Status == BookingInstallmentStatus.Pending
                    && i.DueAt > now
                    && i.DueAt <= until
                    && (i.Booking.Status == BookingStatus.Confirmed || i.Booking.Status == BookingStatus.CheckedIn))
                .Select(i => new
                {
                    i.BookingId,
                    i.Number,
                    i.Amount,
                    i.DueAt,
                    i.Booking.GuestId,
                    i.Booking.Currency
                })
                .ToList();

            var sent = 0;
            foreach (var installment in upcoming)
            {
                // The link is unique per installment, so it doubles as the "already reminded" marker.
                var link = $"/Trips/Details/{installment.BookingId}#installment-{installment.Number}";

                var alreadySent = _db.Notifications.AsNoTracking().Any(n => n.UserId == installment.GuestId
                    && n.Type == NotificationType.InstallmentDue
                    && n.Link == link);
                if (alreadySent)
                    continue;

                _notifications.Notify(installment.GuestId, NotificationType.InstallmentDue,
                    "Installment due soon",
                    $"Installment {installment.Number} of booking #{installment.BookingId} " +
                    $"({installment.Amount:N2} {installment.Currency}) will be charged on {EgyptTime.Format(installment.DueAt)}. " +
                    "Make sure your payment method has enough funds.",
                    link).GetAwaiter().GetResult();
                sent++;
            }

            return (true, $"Sent {sent} installment reminder(s).");
        }
    }
}
