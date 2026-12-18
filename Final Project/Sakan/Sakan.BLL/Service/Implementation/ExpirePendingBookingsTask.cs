using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;

namespace Sakan.BLL.Service.Implementation
{
    internal class ExpirePendingBookingsTask : BookingMaintenanceTaskBase
    {
        public ExpirePendingBookingsTask(IServiceScopeFactory scopeFactory) : base(scopeFactory) { }

        public override string Name => "ExpirePendingBookings";
        protected override BookingStatus FromStatus => BookingStatus.Pending;
        protected override BookingStatus ToStatus => BookingStatus.Expired;
        protected override string Reason => "Host did not respond in time";

        protected override (bool Success, string Message) AfterTransition(IServiceProvider services, int bookingId)
        {
            return services.GetRequiredService<IPaymentService>().ReleaseAuthorization(bookingId);
        }

        protected override void AfterCommit(IServiceProvider services, int bookingId)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var notifications = services.GetRequiredService<INotificationService>();

            var parties = BookingParties.FindAsync(db, bookingId).GetAwaiter().GetResult();
            if (parties == null)
                return;

            notifications.Notify(parties.GuestId, NotificationType.BookingExpired,
                "Booking request expired",
                $"The host did not answer booking #{bookingId} in time. Nothing was charged.",
                $"/Trips/Details/{bookingId}").GetAwaiter().GetResult();

            notifications.Notify(parties.HostId, NotificationType.BookingExpired,
                "A booking request expired",
                $"Booking request #{bookingId} for \"{parties.ListingTitle}\" expired because it was not answered in time.",
                $"/HostBookings/Details/{bookingId}").GetAwaiter().GetResult();
        }
    }
}
