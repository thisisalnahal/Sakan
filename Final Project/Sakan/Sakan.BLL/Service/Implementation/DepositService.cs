using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Finance;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Implementation;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class DepositService : IDepositService
    {
        private readonly ISecurityDepositRepository _deposits;
        private readonly IPaymentAuthorizationRepository _auth;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IPaymentMethodRepo _methods;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IAuditService _audit;
        private readonly INotificationService _notifications;
        private readonly ApplicationDbContext _db;

        public DepositService(ISecurityDepositRepository deposits, IPaymentAuthorizationRepository auth,
            IFinancialTransactionRepository txs, IPaymentMethodRepo methods,
            IDisputeResolutionReadRepository disputes, IAuditService audit,
            INotificationService notifications, ApplicationDbContext db)
        {
            _deposits = deposits; _auth = auth; _txs = txs; _methods = methods;
            _disputes = disputes; _audit = audit; _notifications = notifications; _db = db;
        }

        public async Task<DepositIndexVM> GetIndexAsync(string? status, int page)
        {
            page = FinanceHelpers.NormalizePage(page);
            var paging = new PagingInfo { Page = page };
            var (items, total) = await _deposits.GetPagedAsync(
                FinanceHelpers.ParseEnum<SecurityDepositStatus>(status), page, paging.PageSize);
            paging.TotalCount = total;

            var rows = new List<DepositRowVM>();
            foreach (var d in items)
            {
                string? blocker = null;
                if (d.Status == SecurityDepositStatus.Authorized
                    && await _disputes.HasDepositBlockingDisputeAsync(d.BookingId))
                    blocker = "A dispute on this booking is under review or an open damage claim exists.";

                rows.Add(new DepositRowVM
                {
                    Id = d.Id,
                    BookingId = d.BookingId,
                    Amount = d.Amount,
                    CapturedAmount = d.CapturedAmount,
                    Status = d.Status.ToString(),
                    AuthorizedAtUtc = d.AuthorizedAt,
                    ReleasedAtUtc = d.ReleasedAt,
                    CanRelease = d.Status == SecurityDepositStatus.Authorized && blocker is null,
                    BlockedReason = blocker
                });
            }

            return new DepositIndexVM { Items = rows, Paging = paging, Status = status };
        }

        public async Task<(bool Success, string Message)> ReleaseAsync(int id, string? adminId)
        {
            try
            {
                var deposit = await _deposits.GetByIdAsync(id);
                if (deposit is null) return (false, "Deposit not found.");
                if (deposit.Status == SecurityDepositStatus.Released) return (true, "This deposit was already released.");
                if (deposit.Status != SecurityDepositStatus.Authorized)
                    return (false, $"Only Authorized deposits can be released manually (current: {deposit.Status}).");
                if (await _disputes.HasDepositBlockingDisputeAsync(deposit.BookingId))
                    return (false, "A dispute on this booking is under review or an open damage claim exists.");

                var auth = await _auth.GetByBookingIdAsync(deposit.BookingId);
                if (auth is null) return (false, "No payment authorization found for this booking.");

                var now = DateTime.UtcNow;
                if (deposit.Amount > 0)
                {
                    var returned = _methods.AdjustBalance(auth.PaymentMethodId, deposit.Amount);
                    if (!returned.Success)
                        return (false, "Could not return the deposit funds: " + returned.Message);

                    await _txs.AddAsync(new FinancialTransaction
                    {
                        TransactionType = TransactionType.SecurityRelease,
                        Amount = deposit.Amount,
                        Currency = auth.Currency,
                        Status = TransactionStatus.Completed,
                        IdempotencyKey = $"deposit:release:{deposit.Id}",
                        Reason = adminId is null ? "Automatic deposit release" : "Manual deposit release",
                        CreatedAt = now,
                        CompletedAt = now,
                        BookingId = deposit.BookingId,
                        PaymentAuthorizationId = auth.Id,
                        InitiatedById = adminId
                    });
                }
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
                await _deposits.SaveChangesAsync();

                if (adminId is not null)
                    _audit.Log(adminId, "ReleaseDeposit", nameof(SecurityDeposit), deposit.Id.ToString(),
                        $"Booking {deposit.BookingId}, amount {deposit.Amount:0.00}");

                // The automatic release (adminId == null) is announced by the task after its transaction commits.
                if (adminId is not null && deposit.Amount > 0)
                {
                    var parties = await BookingParties.FindAsync(_db, deposit.BookingId);
                    if (parties != null)
                    {
                        await _notifications.Notify(parties.GuestId, NotificationType.DepositReleased,
                            "Security deposit returned",
                            $"Your security deposit of {deposit.Amount:N2} {auth.Currency} for booking #{deposit.BookingId} was returned to your payment method.",
                            $"/Trips/Details/{deposit.BookingId}");
                    }
                }

                return (true, "Deposit released.");
            }
            catch (Exception ex)
            {
                return (false, "Could not release the deposit: " + ex.GetBaseException().Message);
            }
        }
    }
}