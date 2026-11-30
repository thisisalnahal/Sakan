using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Finance;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Services.Implementation
{
    internal class FinanceStatsService : IFinanceStatsService
    {
        private readonly IHostPayoutRepository _payouts;
        private readonly IHostPenaltyRepository _penalties;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IFinancialTransactionRepository _txs;

        public FinanceStatsService(IHostPayoutRepository payouts, IHostPenaltyRepository penalties,
            ISecurityDepositRepository deposits, IFinancialTransactionRepository txs)
        {
            _payouts = payouts; _penalties = penalties; _deposits = deposits; _txs = txs;
        }

        public List<StatItem> GetStats() => GetStatsAsync().GetAwaiter().GetResult();

        private async Task<List<StatItem>> GetStatsAsync()
        {
            var pending = await _payouts.CountByStatusAsync(PayoutStatus.Pending);
            var (penaltyCount, penaltyRemaining) = await _penalties.GetOpenSummaryAsync();
            var heldDeposits = await _deposits.CountByStatusAsync(SecurityDepositStatus.Authorized);
            var transactions = await _txs.CountAsync();

            return new List<StatItem>
            {
                new() { Label = "Pending payouts", Value = pending.ToString(), Url = "/AdminPayouts?status=Pending" },
                new() { Label = "Open penalties", Value = $"{penaltyCount} ({penaltyRemaining.ToMoney()})", Url = "/AdminPenalties?status=Open" },
                new() { Label = "Held deposits", Value = heldDeposits.ToString(), Url = "/AdminDeposits?status=Authorized" },
                new() { Label = "Ledger transactions", Value = transactions.ToString(), Url = "/AdminLedger" }
            };
        }
    }
}