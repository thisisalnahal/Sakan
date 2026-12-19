using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReleaseDepositsTask : IMaintenanceTask
    {
        private readonly ISecurityDepositRepository _deposits;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IDepositService _depositService;
        private readonly ITransactionManager _tm;
        private readonly INotificationService _notifications;

        public ReleaseDepositsTask(ISecurityDepositRepository deposits, IDisputeResolutionReadRepository disputes,
            IDepositService depositService, ITransactionManager tm, INotificationService notifications)
        {
            _deposits = deposits; _disputes = disputes; _depositService = depositService; _tm = tm;
            _notifications = notifications;
        }

        public string Name => "ReleaseDeposits";

        public (bool Success, string Message) Run() => RunAsync().GetAwaiter().GetResult();

        private async Task<(bool, string)> RunAsync()
        {
            // Read-only snapshot: Authorized deposits whose damage window has ended.
            var list = await _deposits.GetReleasableAsync(DateTime.UtcNow);

            int released = 0, skipped = 0;
            var failures = new List<string>();

            foreach (var item in list)
            {
                if (item.Booking.Status == BookingStatus.Cancelled) { skipped++; continue; }
                if (await _disputes.HasDepositBlockingDisputeAsync(item.BookingId)) { skipped++; continue; }

                // Every deposit starts from a clean tracker, so a failed one cannot leak into the next.
                _deposits.ClearTracking();

                using var tx = _tm.Begin();
                try
                {
                    var result = await _depositService.ReleaseAsync(item.Id, null);
                    if (!result.Success)
                    {
                        tx.Rollback();
                        failures.Add($"#{item.Id}: {result.Message}");
                        continue;
                    }

                    tx.Commit();
                    released++;

                    if (item.Amount > 0)
                    {
                        await _notifications.Notify(item.Booking.GuestId, NotificationType.DepositReleased,
                            "Security deposit returned",
                            $"Your security deposit of {item.Amount:N2} {item.Booking.Currency} for booking #{item.BookingId} was returned to your payment method.",
                            $"/Trips/Details/{item.BookingId}");
                    }
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    failures.Add($"#{item.Id}: {ex.GetBaseException().Message}");
                }
            }

            var message = $"Released {released} deposit(s), skipped {skipped}, {failures.Count} failed.";
            if (failures.Count > 0)
                message += " Failures: " + string.Join(" | ", failures.Take(5));

            return (failures.Count == 0, message);
        }
    }
}