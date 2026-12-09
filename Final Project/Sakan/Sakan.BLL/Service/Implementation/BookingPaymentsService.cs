using Sakan.BLL.ModelVM.Finance;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingPaymentsService : IBookingPaymentsService
    {
        private readonly IFinanceBookingRepository _bookings;
        private readonly IFinancialTransactionRepository _txs;

        public BookingPaymentsService(IFinanceBookingRepository bookings, IFinancialTransactionRepository txs)
        {
            _bookings = bookings; _txs = txs;
        }

        private static readonly Dictionary<TransactionType, string> Labels = new()
        {
            [TransactionType.Authorization] = "Payment authorized",
            [TransactionType.AuthorizationRelease] = "Authorization released",
            [TransactionType.Capture] = "Rental charged",
            [TransactionType.Refund] = "Refund",
            [TransactionType.SecurityCapture] = "Deposit used for damages",
            [TransactionType.SecurityRelease] = "Deposit released",
            [TransactionType.Payout] = "Payout to host",
            [TransactionType.PlatformFee] = "Platform fee",
            [TransactionType.PenaltyDeduction] = "Penalty deducted"
        };

        private static readonly TransactionType[] HostSide =
            { TransactionType.Payout, TransactionType.PlatformFee, TransactionType.PenaltyDeduction, TransactionType.SecurityCapture };

        public async Task<BookingPaymentsVM?> GetAsync(int bookingId, string userId, bool isAdmin)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return null;

            var isGuest = info.GuestId == userId;
            var isHost = info.HostId == userId;
            if (!isAdmin && !isGuest && !isHost) return null;

            var txs = await _txs.GetByBookingIdAsync(bookingId);
            IEnumerable<DAL.Entities.FinancialTransaction> visible = txs;
            if (!isAdmin)
                visible = isGuest
                    ? txs.Where(t => !HostSide.Contains(t.TransactionType) || t.TransactionType == TransactionType.SecurityCapture)
                    : txs.Where(t => HostSide.Contains(t.TransactionType));

            return new BookingPaymentsVM
            {
                BookingId = bookingId,
                IsAdmin = isAdmin,
                Rows = visible.OrderBy(t => t.CreatedAt).Select(t => new PaymentRowVM
                {
                    CreatedAtUtc = t.CreatedAt,
                    Label = Labels.GetValueOrDefault(t.TransactionType, t.TransactionType.ToString()),
                    TransactionType = t.TransactionType.ToString(),
                    Amount = t.Amount,
                    Currency = t.Currency,
                    Status = t.Status.ToString()
                }).ToList()
            };
        }
    }
}
