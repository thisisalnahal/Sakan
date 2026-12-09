using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReleaseDepositsTask : IMaintenanceTask
    {
        private readonly ISecurityDepositRepository _deposits;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IDepositService _depositService;
        private readonly ITransactionManager _tm;

        public ReleaseDepositsTask(ISecurityDepositRepository deposits, IDisputeResolutionReadRepository disputes,
            IDepositService depositService, ITransactionManager tm)
        {
            _deposits = deposits; _disputes = disputes; _depositService = depositService; _tm = tm;
        }

        public string Name => "ReleaseDeposits";

        public (bool Success, string Message) Run() => RunAsync().GetAwaiter().GetResult();

        private async Task<(bool, string)> RunAsync()
        {
            var list = await _deposits.GetReleasableAsync(DateTime.UtcNow);
            int released = 0;

            foreach (var deposit in list)
            {
                if (deposit.Booking.Status == BookingStatus.Cancelled) continue;
                if (await _disputes.HasDepositBlockingDisputeAsync(deposit.BookingId)) continue;

                using var tx = _tm.Begin();
                try
                {
                    var result = await _depositService.ReleaseAsync(deposit.Id, null);
                    if (!result.Success)
                    {
                        tx.Rollback();
                        return (false, $"Stopped at deposit #{deposit.Id}: {result.Message} (released {released})");
                    }
                    tx.Commit();
                    released++;
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    return (false, $"Deposit #{deposit.Id} failed: {ex.GetBaseException().Message} (released {released})");
                }
            }
            return (true, $"Released {released} deposit(s).");
        }
    }
}
