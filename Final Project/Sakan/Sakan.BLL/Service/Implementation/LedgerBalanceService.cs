using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.ViewModels.Finance;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal static class BalanceCalculator
    {
        // Rule: Captured = Refunds + Paid rental payouts (Payout + PlatformFee + PenaltyDeduction) + rental payouts still held
        public static LedgerBalanceVM Calculate(Booking booking, List<FinancialTransaction> txs)
        {
            decimal Sum(TransactionType type) => txs
                .Where(t => t.TransactionType == type && t.Status == Enums.Completed)
                .Sum(t => t.Amount);

            var rentalPayouts = booking.HostPayouts.Where(p => p.PayoutType == PayoutType.RentalRelease).ToList();

            decimal released = 0;
            foreach (var p in rentalPayouts.Where(p => p.Status == PayoutStatus.Paid))
            {
                released += txs
                    .Where(t => t.HostPayoutId == p.Id && t.Status == Enums.Completed
                                && (t.TransactionType == TransactionType.Payout
                                    || t.TransactionType == TransactionType.PlatformFee
                                    || t.TransactionType == TransactionType.PenaltyDeduction))
                    .Sum(t => t.Amount);
            }

            var held = rentalPayouts
                .Where(p => p.Status == PayoutStatus.Pending || p.Status == PayoutStatus.OnHold || p.Status == PayoutStatus.Failed)
                .Sum(p => p.GrossAmount);

            var captured = Sum(TransactionType.Capture);
            var refunded = Sum(TransactionType.Refund);
            var accounted = refunded + released + held;
            var depositLedger = Sum(TransactionType.SecurityCapture);
            var depositCached = booking.SecurityDeposit?.CapturedAmount ?? 0m;

            var vm = new LedgerBalanceVM
            {
                BookingId = booking.Id,
                Currency = booking.Currency,
                Captured = captured,
                Refunded = refunded,
                ReleasedToHost = released,
                HeldByPlatform = held,
                Accounted = accounted,
                Difference = captured - accounted,
                DepositCapturedLedger = depositLedger,
                DepositCapturedCached = depositCached,
                DepositBalanced = depositLedger == depositCached
            };
            vm.IsBalanced = vm.Difference == 0 && vm.DepositBalanced;
            return vm;
        }

        // alias so the code above reads cleanly
        private static class Enums
        {
            public const TransactionStatus Completed = TransactionStatus.Completed;
        }
    }

    internal class LedgerBalanceService : ILedgerBalanceService
    {
        private readonly IFinancialTransactionRepository _txs;
        public LedgerBalanceService(IFinancialTransactionRepository txs) => _txs = txs;

        public async Task<LedgerBalanceVM?> GetBalanceAsync(int bookingId)
        {
            var booking = await _txs.GetBookingWithFinanceAsync(bookingId);
            if (booking is null) return null;
            var txs = await _txs.GetByBookingIdAsync(bookingId);
            return BalanceCalculator.Calculate(booking, txs);
        }
    }
}