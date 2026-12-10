using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PaymentService : IPaymentService
    {
        private readonly IFinanceBookingRepository _bookings;
        private readonly IPaymentMethodRepo _methods;
        private readonly IPaymentAuthorizationRepository _auth;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IHostPayoutRepository _payouts;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IOptions<PlatformOptions> _options;

        public PaymentService(IFinanceBookingRepository bookings, IPaymentMethodRepo methods,
            IPaymentAuthorizationRepository auth, ISecurityDepositRepository deposits,
            IHostPayoutRepository payouts, IFinancialTransactionRepository txs,
            IOptions<PlatformOptions> options)
        {
            _bookings = bookings; _methods = methods; _auth = auth; _deposits = deposits;
            _payouts = payouts; _txs = txs; _options = options;
        }

        public (bool Success, string Message) Authorize(int bookingId, int paymentMethodId) =>
            AuthorizeAsync(bookingId, paymentMethodId).GetAwaiter().GetResult();
        public (bool Success, string Message) CaptureRental(int bookingId) =>
            CaptureAsync(bookingId).GetAwaiter().GetResult();
        public (bool Success, string Message) ReleaseAuthorization(int bookingId) =>
            ReleaseAuthAsync(bookingId).GetAwaiter().GetResult();
        public (bool Success, string Message) RefundForCancellation(int bookingId, decimal refundPercentage) =>
            RefundAsync(bookingId, refundPercentage).GetAwaiter().GetResult();

        private static FinancialTransaction NewTx(TransactionType type, decimal amount, string currency,
            string key, string reason, int bookingId, DateTime now) => new()
            {
                TransactionType = type,
                Amount = amount,
                Currency = currency,
                Status = TransactionStatus.Completed,
                IdempotencyKey = key,
                Reason = reason,
                CreatedAt = now,
                CompletedAt = now,
                BookingId = bookingId
            };

        // ---------- Authorize: checks the simulated balance but does NOT deduct it ----------
        private async Task<(bool, string)> AuthorizeAsync(int bookingId, int paymentMethodId)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            if (await _auth.GetByBookingIdAsync(bookingId) is not null)
                return (true, "Payment was already authorized.");

            var method = _methods.GetById(paymentMethodId);
            if (!method.Success || method.Data is null
                || method.Data.UserId != info.GuestId || !method.Data.IsActive)
                return (false, "The selected payment method is not available.");

            var now = DateTime.UtcNow;
            if (method.Data.ExpiryYear is int y && method.Data.ExpiryMonth is int m
                && (y < now.Year || (y == now.Year && m < now.Month)))
                return (false, "The selected card has expired.");

            if (method.Data.Balance < info.TotalAmount)
                return (false, "Payment failed: insufficient balance on the selected payment method.");

            var auth = new PaymentAuthorization
            {
                BookingId = bookingId,
                PaymentMethodId = paymentMethodId,
                Amount = info.TotalAmount,
                Currency = info.Currency,
                Status = PaymentAuthorizationStatus.Authorized,
                IdempotencyKey = $"booking:{bookingId}:authorization",
                AuthorizedAt = now
            };
            await _auth.AddAsync(auth);

            if (info.SecurityDepositAmount > 0)
            {
                await _deposits.AddAsync(new SecurityDeposit
                {
                    BookingId = bookingId,
                    Amount = info.SecurityDepositAmount,
                    CapturedAmount = 0,
                    Status = SecurityDepositStatus.Authorized,
                    AuthorizedAt = now
                });
            }

            var tx = NewTx(TransactionType.Authorization, info.TotalAmount, info.Currency,
                $"booking:{bookingId}:authorization", "Booking authorization", bookingId, now);
            tx.PaymentAuthorization = auth;
            await _txs.AddAsync(tx);

            await _txs.SaveChangesAsync();
            return (true, "Payment authorized.");
        }

        // ---------- CaptureRental: charge the rental part, create the escrowed host payout ----------
        private async Task<(bool, string)> CaptureAsync(int bookingId)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");
            if (auth.Status == PaymentAuthorizationStatus.Released)
                return (false, "The authorization was already released.");

            var key = $"booking:{bookingId}:capture";
            if (await _txs.GetByIdempotencyKeyAsync(key) is not null)
                return (true, "Rental was already captured.");

            var now = DateTime.UtcNow;
            var tx = NewTx(TransactionType.Capture, info.RentalAmount, auth.Currency, key, "Rental captured", bookingId, now);
            tx.PaymentAuthorizationId = auth.Id;
            await _txs.AddAsync(tx);

            auth.Status = info.SecurityDepositAmount > 0
                ? PaymentAuthorizationStatus.PartiallyCaptured
                : PaymentAuthorizationStatus.Captured;

            if (await _payouts.GetByBookingAndTypeAsync(bookingId, PayoutType.RentalRelease) is null)
            {
                var commission = MoneyMath.Percent(info.RentalAmount, info.CommissionRate);
                await _payouts.AddAsync(new HostPayout
                {
                    BookingId = bookingId,
                    HostId = info.HostId,
                    PayoutType = PayoutType.RentalRelease,
                    GrossAmount = info.RentalAmount,
                    CommissionAmount = commission,
                    PenaltyDeductionAmount = 0,
                    NetAmount = info.RentalAmount - commission,
                    Currency = info.Currency,
                    Status = PayoutStatus.Pending,
                    ScheduledAt = info.IssueWindowEndsAt ?? info.CheckIn.AddHours(_options.Value.IssueWindowHours)
                });
            }

            await _txs.SaveChangesAsync();
            return (true, "Rental captured.");
        }

        // ---------- ReleaseAuthorization: reject / expire (nothing was captured) ----------
        private async Task<(bool, string)> ReleaseAuthAsync(int bookingId)
        {
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (true, "Nothing to release.");
            if (auth.Status == PaymentAuthorizationStatus.Released) return (true, "Already released.");
            if (await _txs.GetByIdempotencyKeyAsync($"booking:{bookingId}:capture") is not null)
                return (false, "The rental was already captured; use a refund instead.");

            var now = DateTime.UtcNow;
            var tx = NewTx(TransactionType.AuthorizationRelease, auth.Amount, auth.Currency,
                $"booking:{bookingId}:authorization-release", "Authorization released", bookingId, now);
            tx.PaymentAuthorizationId = auth.Id;
            await _txs.AddAsync(tx);
            auth.Status = PaymentAuthorizationStatus.Released;

            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            if (deposit is not null && deposit.Status != SecurityDepositStatus.Released)
            {
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
            }

            await _txs.SaveChangesAsync();
            return (true, "Authorization released.");
        }

        // ---------- RefundForCancellation: refund % of rental, rest goes to host, deposit fully released ----------
        private async Task<(bool, string)> RefundAsync(int bookingId, decimal refundPercentage)
        {
            if (refundPercentage < 0 || refundPercentage > 100)
                return (false, "Refund percentage must be between 0 and 100.");

            var refundKey = $"booking:{bookingId}:refund:cancel";
            if (await _txs.GetByIdempotencyKeyAsync(refundKey) is not null)
                return (true, "Cancellation refund was already applied.");

            // Never captured (e.g. still Pending): just release the authorization
            if (await _txs.GetByIdempotencyKeyAsync($"booking:{bookingId}:capture") is null)
                return await ReleaseAuthAsync(bookingId);

            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");
            var payout = await _payouts.GetByBookingAndTypeAsync(bookingId, PayoutType.RentalRelease);
            if (payout is null) return (false, "No rental payout found for this booking.");
            if (payout.Status != PayoutStatus.Pending)
                return (false, $"The rental payout is {payout.Status}; it can no longer be refunded.");

            var now = DateTime.UtcNow;
            var refund = MoneyMath.Round(info.RentalAmount * refundPercentage / 100m);

            if (refund > 0)
            {
                var tx = NewTx(TransactionType.Refund, refund, auth.Currency, refundKey,
                    $"Cancellation refund ({refundPercentage:0.##}%)", bookingId, now);
                tx.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(tx);
            }

            // What the host keeps (commission only on that part)
            var gross = info.RentalAmount - refund;
            var commission = MoneyMath.Percent(gross, info.CommissionRate);
            payout.GrossAmount = gross;
            payout.CommissionAmount = commission;
            payout.PenaltyDeductionAmount = 0;
            payout.NetAmount = gross - commission;
            payout.Status = gross > 0 ? PayoutStatus.Pending : PayoutStatus.Cancelled;

            // Deposit is always released in full on cancellation
            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            if (deposit is not null && deposit.Status == SecurityDepositStatus.Authorized && deposit.Amount > 0)
            {
                var rel = NewTx(TransactionType.SecurityRelease, deposit.Amount, auth.Currency,
                    $"booking:{bookingId}:security-release", "Deposit released on cancellation", bookingId, now);
                rel.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(rel);
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
            }

            await _txs.SaveChangesAsync();
            return (true, "Cancellation refund applied.");
        }
    }
}