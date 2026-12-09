using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReleasePayoutsTask : IMaintenanceTask
    {
        private readonly IHostPayoutRepository _payouts;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IPayoutService _payoutService;
        private readonly ITransactionManager _tm;

        public ReleasePayoutsTask(IHostPayoutRepository payouts, IDisputeResolutionReadRepository disputes,
            IPayoutService payoutService, ITransactionManager tm)
        {
            _payouts = payouts; _disputes = disputes; _payoutService = payoutService; _tm = tm;
        }

        public string Name => "ReleasePayouts";

        public (bool Success, string Message) Run() => RunAsync().GetAwaiter().GetResult();

        private async Task<(bool, string)> RunAsync()
        {
            var due = await _payouts.GetDueRentalPayoutsAsync(DateTime.UtcNow);
            int paid = 0, held = 0;

            foreach (var payout in due)
            {
                using var tx = _tm.Begin();
                try
                {
                    if (await _disputes.HasOpenDisputeAsync(payout.BookingId))
                    {
                        payout.Status = PayoutStatus.OnHold;
                        await _payouts.SaveChangesAsync();
                        tx.Commit();
                        held++;
                        continue;
                    }

                    var result = await _payoutService.ReleaseAsync(payout.Id, null);
                    if (!result.Success)
                    {
                        tx.Rollback();
                        // stop: the failed entity is still tracked in this scope, the next run starts clean
                        return (false, $"Stopped at payout #{payout.Id}: {result.Message} (paid {paid}, held {held})");
                    }
                    tx.Commit();
                    paid++;
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    return (false, $"Payout #{payout.Id} failed: {ex.GetBaseException().Message} (paid {paid}, held {held})");
                }
            }
            return (true, $"Released {paid} payout(s), put {held} on hold.");
        }
    }
}
