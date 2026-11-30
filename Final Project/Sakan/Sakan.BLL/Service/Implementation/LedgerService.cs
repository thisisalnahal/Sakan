using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.ViewModels.Finance;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class LedgerService : ILedgerService
    {
        private readonly IFinancialTransactionRepository _txs;
        public LedgerService(IFinancialTransactionRepository txs) => _txs = txs;

        public async Task<LedgerIndexVM> GetIndexAsync(string? type, string? status, int? bookingId, DateTime? from, DateTime? to, int page)
        {
            page = FinanceHelpers.NormalizePage(page);
            var paging = new PagingInfo { Page = page };

            var (items, total) = await _txs.GetPagedAsync(
                FinanceHelpers.ParseEnum<TransactionType>(type),
                FinanceHelpers.ParseEnum<TransactionStatus>(status),
                bookingId,
                FinanceHelpers.CairoStartToUtc(from),
                FinanceHelpers.CairoEndToUtc(to),
                page, paging.PageSize);
            paging.TotalCount = total;

            return new LedgerIndexVM
            {
                Items = items.Select(FinanceHelpers.ToRow).ToList(),
                Paging = paging,
                Type = type,
                Status = status,
                BookingId = bookingId,
                From = from,
                To = to
            };
        }

        public async Task<LedgerBookingVM?> GetBookingLedgerAsync(int bookingId)
        {
            var booking = await _txs.GetBookingWithFinanceAsync(bookingId);
            if (booking is null) return null;
            var txs = await _txs.GetByBookingIdAsync(bookingId);

            return new LedgerBookingVM
            {
                BookingId = booking.Id,
                BookingStatus = booking.Status.ToString(),
                Currency = booking.Currency,
                RentalAmount = booking.RentalAmount,
                SecurityDepositAmount = booking.SecurityDepositAmount,
                TotalAmount = booking.TotalAmount,
                CommissionRate = booking.CommissionRate,
                AuthorizationStatus = booking.PaymentAuthorization?.Status.ToString(),
                AuthorizationAmount = booking.PaymentAuthorization?.Amount,
                DepositStatus = booking.SecurityDeposit?.Status.ToString(),
                DepositAmount = booking.SecurityDeposit?.Amount,
                DepositCaptured = booking.SecurityDeposit?.CapturedAmount,
                Balance = BalanceCalculator.Calculate(booking, txs),
                Transactions = txs.Select(FinanceHelpers.ToRow).ToList(),
                Payouts = booking.HostPayouts.OrderBy(p => p.Id).Select(FinanceHelpers.ToRow).ToList()
            };
        }
    }
}