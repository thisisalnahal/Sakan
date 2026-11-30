using Sakan.BLL.ViewModels.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface ILedgerBalanceService
    {
        // Numbers for one booking and whether its ledger is balanced. Null if the booking doesn't exist.
        Task<LedgerBalanceVM?> GetBalanceAsync(int bookingId);
    }
}