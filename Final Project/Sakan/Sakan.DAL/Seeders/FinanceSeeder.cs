using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Seeders
{
    // Owner: M4. Builds the money side of every seeded booking (authorization, capture, refund,
    // payout, deposit, host penalty). Every booking ends up balanced in the ledger.
    // Safe to run many times: it does nothing if any finance data already exists.
    // Needs the M3 bookings first.
    internal static class FinanceSeeder
    {
        public static void Run(ApplicationDbContext db)
        {
            if (db.Set<PaymentAuthorization>().Any() || db.Set<SecurityDeposit>().Any()
                || db.Set<FinancialTransaction>().Any() || db.Set<HostPayout>().Any()
                || db.Set<HostPenalty>().Any())
                return;

            var bookings = db.Bookings.OrderBy(b => b.Id).ToList();
            if (!bookings.Any())
                return;

            // Booking -> host of its property (Booking > Listing > RentalUnit > Property)
            var hostByBooking = (from b in db.Bookings
                                 join l in db.Listings on b.ListingId equals l.Id
                                 join u in db.RentalUnits on l.RentalUnitId equals u.Id
                                 join p in db.Properties on u.PropertyId equals p.Id
                                 select new { BookingId = b.Id, p.HostId })
                                .ToDictionary(x => x.BookingId, x => x.HostId);

            // One default payment method per user (unique index)
            var paymentMethodByUser = db.PaymentMethods
                .Where(p => p.IsDefault)
                .ToDictionary(p => p.UserId, p => p.Id);

            var policies = db.CancellationPolicies
                .Include(p => p.CancellationPolicyRules)
                .ToDictionary(p => p.Id);

            var now = DateTime.UtcNow;

            var authorizations = new List<PaymentAuthorization>();
            var deposits = new List<SecurityDeposit>();
            var payouts = new List<HostPayout>();
            var penalties = new List<HostPenalty>();
            var transactions = new List<FinancialTransaction>();

            decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

            void AddTx(Booking booking, TransactionType type, decimal amount, DateTime at, string keySuffix,
                PaymentAuthorization? auth, HostPayout? payout, string? reason)
            {
                transactions.Add(new FinancialTransaction
                {
                    BookingId = booking.Id,
                    TransactionType = type,
                    Amount = amount,
                    Currency = booking.Currency,
                    Status = TransactionStatus.Completed,
                    IdempotencyKey = $"booking:{booking.Id}:{keySuffix}",
                    Reason = reason,
                    PaymentAuthorization = auth,   // guest side types
                    HostPayout = payout,           // Payout, PlatformFee, PenaltyDeduction
                    CreatedAt = at,
                    CompletedAt = at
                });
            }

            HostPayout NewPayout(Booking booking, string hostId, decimal gross,
                PayoutStatus status, DateTime? scheduledAt)
            {
                var commission = Round(gross * booking.CommissionRate);
                return new HostPayout
                {
                    BookingId = booking.Id,
                    HostId = hostId,
                    PayoutType = PayoutType.RentalRelease,
                    GrossAmount = gross,
                    CommissionAmount = commission,
                    PenaltyDeductionAmount = 0m,
                    NetAmount = gross - commission,
                    Currency = booking.Currency,
                    Status = status,
                    ScheduledAt = scheduledAt
                };
            }

            void MarkPaid(Booking booking, HostPayout payout, DateTime paidAt)
            {
                payout.Status = PayoutStatus.Paid;
                payout.PaidAt = paidAt;

                AddTx(booking, TransactionType.Payout, payout.NetAmount, paidAt, "payout:rental", null, payout, null);
                if (payout.CommissionAmount > 0)
                    AddTx(booking, TransactionType.PlatformFee, payout.CommissionAmount, paidAt, "platformfee:rental", null, payout, null);
            }

            foreach (var b in bookings)
            {
                if (!hostByBooking.TryGetValue(b.Id, out var hostId))
                    continue;
                if (!paymentMethodByUser.TryGetValue(b.GuestId, out var paymentMethodId))
                    continue;

                var rental = b.RentalAmount;
                var depositAmount = b.SecurityDepositAmount;
                var confirmedAt = b.ConfirmedAt ?? b.CreatedAt;

                // Every booking starts with one successful authorization (rental + deposit).
                var auth = new PaymentAuthorization
                {
                    BookingId = b.Id,
                    PaymentMethodId = paymentMethodId,
                    Amount = rental + depositAmount,
                    Currency = b.Currency,
                    Status = PaymentAuthorizationStatus.Authorized,
                    IdempotencyKey = $"booking:{b.Id}:authorization",
                    AuthorizedAt = b.CreatedAt
                };
                authorizations.Add(auth);
                AddTx(b, TransactionType.Authorization, auth.Amount, b.CreatedAt, "authorization", auth, null, null);

                SecurityDeposit? deposit = null;
                if (depositAmount > 0)
                {
                    deposit = new SecurityDeposit
                    {
                        BookingId = b.Id,
                        Amount = depositAmount,
                        CapturedAmount = 0m,
                        Status = SecurityDepositStatus.Authorized,
                        AuthorizedAt = b.CreatedAt
                    };
                    deposits.Add(deposit);
                }

                // The rental is captured into the simulated escrow; the deposit stays authorized.
                void CaptureRental()
                {
                    AddTx(b, TransactionType.Capture, rental, confirmedAt, "capture", auth, null, null);
                    auth.Status = deposit != null
                        ? PaymentAuthorizationStatus.PartiallyCaptured
                        : PaymentAuthorizationStatus.Captured;
                }

                // Rejected or expired: everything that was authorized is released.
                void ReleaseAuthorization(DateTime at)
                {
                    AddTx(b, TransactionType.AuthorizationRelease, auth.Amount, at, "auth-release", auth, null, null);
                    auth.Status = PaymentAuthorizationStatus.Released;

                    if (deposit != null)
                    {
                        deposit.Status = SecurityDepositStatus.Released;
                        deposit.ReleasedAt = at;
                    }
                }

                // The deposit alone is released (cancelled booking, or no damage claim).
                void ReleaseDeposit(DateTime at)
                {
                    if (deposit == null)
                        return;

                    AddTx(b, TransactionType.SecurityRelease, deposit.Amount - deposit.CapturedAmount, at, "security-release", auth, null, null);
                    deposit.Status = SecurityDepositStatus.Released;
                    deposit.ReleasedAt = at;
                }

                switch (b.Status)
                {
                    case BookingStatus.Pending:
                        // Authorized only: nothing is captured until the host accepts.
                        break;

                    case BookingStatus.Confirmed:
                    case BookingStatus.CheckedIn:
                        // Rental held in escrow until the 24h issue window ends.
                        CaptureRental();
                        payouts.Add(NewPayout(b, hostId, rental, PayoutStatus.Pending, b.IssueWindowEndsAt));
                        break;

                    case BookingStatus.Completed:
                        {
                            CaptureRental();

                            // There are no background jobs in this phase, so a recent due payout stays Pending
                            // and the admin releases it with the Release button. Older ones are already paid.
                            var issueEnd = b.IssueWindowEndsAt ?? b.CheckIn.AddHours(24);
                            var payout = NewPayout(b, hostId, rental, PayoutStatus.Pending, issueEnd);
                            payouts.Add(payout);
                            if (issueEnd <= now.AddDays(-7))
                                MarkPaid(b, payout, issueEnd.AddHours(2));

                            // Same idea for the deposit: only a very old one is already released.
                            var damageEnd = b.DamageWindowEndsAt ?? b.CheckOut.AddHours(48);
                            if (deposit != null && damageEnd <= now.AddDays(-30))
                            {
                                ReleaseDeposit(damageEnd.AddHours(2));
                                auth.Status = PaymentAuthorizationStatus.Captured;
                            }
                            break;
                        }

                    case BookingStatus.Cancelled:
                        {
                            var cancelledAt = b.CancelledAt ?? now;

                            if (b.ConfirmedAt == null)
                            {
                                ReleaseAuthorization(cancelledAt);
                                break;
                            }

                            CaptureRental();

                            var byHost = b.CancelledById != null && b.CancelledById != b.GuestId;
                            var hoursBeforeCheckIn = (b.CheckIn - cancelledAt).TotalHours;

                            decimal refund;
                            if (byHost)
                            {
                                refund = rental;   // a host cancellation always refunds the guest in full
                            }
                            else
                            {
                                policies.TryGetValue(b.CancellationPolicyId, out var policy);
                                refund = Round(rental * RefundPercent(policy, hoursBeforeCheckIn) / 100m);
                            }

                            if (refund > 0)
                                AddTx(b, TransactionType.Refund, refund, cancelledAt, "refund:cancel", auth,
                                    null, byHost ? "Cancelled by host" : "Cancelled by guest");

                            var remaining = rental - refund;
                            payouts.Add(remaining > 0
                                ? NewPayout(b, hostId, remaining, PayoutStatus.Pending, cancelledAt)
                                : NewPayout(b, hostId, 0m, PayoutStatus.Cancelled, null));

                            ReleaseDeposit(cancelledAt);
                            auth.Status = PaymentAuthorizationStatus.Captured;

                            if (byHost)
                            {
                                var penaltyAmount = Round(rental * PenaltyRate(hoursBeforeCheckIn));
                                penalties.Add(new HostPenalty
                                {
                                    HostId = hostId,
                                    CancelledBookingId = b.Id,
                                    Amount = penaltyAmount,
                                    RemainingAmount = penaltyAmount,
                                    Status = HostPenaltyStatus.Open,
                                    CreatedAt = cancelledAt
                                });
                            }
                            break;
                        }

                    case BookingStatus.Rejected:
                        ReleaseAuthorization(b.CreatedAt.AddHours(4));
                        break;

                    case BookingStatus.Expired:
                        ReleaseAuthorization(b.ExpiresAt ?? b.CreatedAt.AddHours(24));
                        break;
                }
            }

            db.Set<PaymentAuthorization>().AddRange(authorizations);
            db.Set<SecurityDeposit>().AddRange(deposits);
            db.Set<HostPayout>().AddRange(payouts);
            db.Set<HostPenalty>().AddRange(penalties);
            db.Set<FinancialTransaction>().AddRange(transactions);
            db.SaveChanges();
        }

        // Picks the rule with the largest MinHoursBeforeCheckIn that is <= the hours left.
        private static decimal RefundPercent(CancellationPolicy? policy, double hoursBeforeCheckIn)
        {
            if (policy == null)
                return 0m;

            var rule = policy.CancellationPolicyRules
                .Where(r => r.MinHoursBeforeCheckIn <= hoursBeforeCheckIn)
                .OrderByDescending(r => r.MinHoursBeforeCheckIn)
                .FirstOrDefault();

            return rule?.RefundPercentage ?? 0m;
        }

        // Same tiers as Platform:HostPenaltyTiers in appsettings.json.
        private static decimal PenaltyRate(double hoursBeforeCheckIn)
        {
            if (hoursBeforeCheckIn >= 336) return 0.10m;
            if (hoursBeforeCheckIn >= 48) return 0.25m;
            return 0.50m;
        }
    }
}