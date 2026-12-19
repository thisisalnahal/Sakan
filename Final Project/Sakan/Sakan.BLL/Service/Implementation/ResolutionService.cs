using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Dispute;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ResolutionService : IResolutionService
    {
        private readonly IDisputeService _disputeService;
        private readonly IDisputeRepository _disputeRepo;
        private readonly IDisputeResolutionRepository _resolutionRepo;
        private readonly IResolutionFinanceService _financeService;   
        private readonly IBlockService _blockService;                 
        private readonly IAuditService _auditService;                
        private readonly INotificationService _notifications;
        private readonly ApplicationDbContext _db;

        public ResolutionService(
            IDisputeService disputeService,
            IDisputeRepository disputeRepo,
            IDisputeResolutionRepository resolutionRepo,
            IResolutionFinanceService financeService,
            IBlockService blockService,
            IAuditService auditService,
            INotificationService notifications,
            ApplicationDbContext db)
        {
            _disputeService = disputeService;
            _disputeRepo = disputeRepo;
            _resolutionRepo = resolutionRepo;
            _financeService = financeService;
            _blockService = blockService;
            _auditService = auditService;
            _notifications = notifications;
            _db = db;
        }

      
        public (bool Success, string Message, ResolveViewModel? Item) GetResolveForm(int disputeId)
        {
            var (ok, message, details) = _disputeService.GetById(disputeId);
            if (!ok || details == null)
                return (false, message, null);

            if (details.Status == DisputeStatus.Resolved || details.Status == DisputeStatus.Rejected)
                return (false, "This dispute is already closed", null);

            if (details.Status == DisputeStatus.Open)
                return (false, "Take the dispute for review before resolving it", null);

            var vm = new ResolveViewModel
            {
                DisputeId = details.Id,
                DisputeType = details.DisputeType,
                Status = details.Status,
                BookingId = details.BookingId,
                ListingTitle = details.ListingTitle,
                Currency = details.Currency,
                RentalAmount = details.RentalAmount,
                DepositRemaining = details.DepositRemaining,
                ResolutionPending = details.ResolutionPending,
                ExistingResolution = details.Resolution
            };

           
            if (details.Resolution != null)
            {
                vm.Decision = details.Resolution.Decision;
                vm.GuestRefundAmount = details.Resolution.GuestRefundAmount;
                vm.HostReleaseAmount = details.Resolution.HostReleaseAmount;
                vm.DepositCapturedAmount = details.Resolution.DepositCapturedAmount;
                vm.AdminNotes = details.Resolution.AdminNotes;
            }

            return (true, "OK", vm);
        }

   
        public (bool Success, string Message) Resolve(ResolveViewModel model, string adminId)
        {
            if (model == null)
                return (false, "Invalid request");
            if (string.IsNullOrWhiteSpace(adminId))
                return (false, "Admin id is required");

            var (ok, message, details) = _disputeService.GetById(model.DisputeId);
            if (!ok || details == null)
                return (false, message);

            if (details.Status == DisputeStatus.Resolved || details.Status == DisputeStatus.Rejected)
                return (false, "This dispute is already closed");

            var (readError, readMessage, existing) = _resolutionRepo.GetByDisputeId(details.Id);
            if (readError)
                return (false, readMessage ?? "Could not read the resolution");

            var (blockOk, blockMessage, blockStart, blockEnd) = ValidateBlockDates(details, model);
            if (!blockOk)
                return (false, blockMessage);

            DisputeResolution resolution;

            if (existing != null)
            {
   
                resolution = existing;
            }
            else
            {
                if (details.Status != DisputeStatus.UnderReview)
                    return (false, "Take the dispute for review before resolving it");

                var (valid, validationMessage) = ValidateDecision(details, model);
                if (!valid)
                    return (false, validationMessage);

      
                resolution = new DisputeResolution
                {
                    DisputeId = details.Id,
                    AdminId = adminId,
                    Decision = model.Decision,
                    GuestRefundAmount = Round(model.GuestRefundAmount),
                    HostReleaseAmount = Round(model.HostReleaseAmount),
                    DepositCapturedAmount = Round(model.DepositCapturedAmount),
                    AdminNotes = model.AdminNotes.Trim(),
                    ResolvedAt = DateTime.UtcNow
                };

                var (createError, createMessage) = _resolutionRepo.Create(resolution);
                if (createError)
                    return (false, createMessage ?? "Could not save the resolution");

                _auditService.Log(adminId, "RecordResolution", "Dispute", details.Id.ToString(),
                    $"Decision={resolution.Decision}");
            }

            var (financeOk, financeMessage) = _financeService.ApplyResolution(resolution.Id, adminId);
            if (!financeOk)
                return (false, $"The decision was saved but the money step failed: {financeMessage}. Press Retry.");

            if (blockStart.HasValue && blockEnd.HasValue)
            {
                var reason = $"Dispute #{details.Id} resolution";
                var (addOk, addMessage) = _blockService.AddAdminBlock(
                    details.RentalUnitId, blockStart.Value, blockEnd.Value, reason, resolution.Id, adminId);
                if (!addOk)
                    return (false, $"The money step is done but blocking the dates failed: {addMessage}. Press Retry.");
            }

            var newStatus = resolution.Decision == ResolutionDecision.Rejected
                ? DisputeStatus.Rejected
                : DisputeStatus.Resolved;

            var (getError, getMessage, dispute) = _disputeRepo.GetById(details.Id);
            if (getError || dispute == null)
                return (false, getMessage ?? "Dispute not found");

            dispute.Status = newStatus;
            var (editError, editMessage) = _disputeRepo.Edit(dispute, details.Id);
            if (editError)
                return (false, editMessage ?? "Could not update the dispute status");

            _auditService.Log(adminId, "ResolveDispute", "Dispute", details.Id.ToString(),
                $"Decision={resolution.Decision}; GuestRefund={resolution.GuestRefundAmount}; " +
                $"HostRelease={resolution.HostReleaseAmount}; DepositCaptured={resolution.DepositCapturedAmount}; " +
                $"Block={(blockStart.HasValue ? "yes" : "no")}");

            NotifyParties(details, resolution, newStatus);

            return (true, "Dispute resolved");
        }

        private void NotifyParties(DisputeDetailsViewModel details, DisputeResolution resolution, DisputeStatus status)
        {
            try
            {
                var parties = BookingParties.FindAsync(_db, details.BookingId).GetAwaiter().GetResult();
                if (parties == null)
                    return;

                var outcome = status == DisputeStatus.Rejected ? "rejected" : "resolved";
                var currency = details.Currency;
                var link = $"/Reports/Details/{details.Id}";
                var intro = $"Dispute #{details.Id} on booking #{details.BookingId} was {outcome} by an admin.";

                var guestText = intro;
                if (resolution.GuestRefundAmount > 0)
                    guestText += $" A refund of {resolution.GuestRefundAmount:N2} {currency} was issued to you.";
                if (resolution.DepositCapturedAmount > 0)
                    guestText += $" {resolution.DepositCapturedAmount:N2} {currency} was taken from your security deposit.";

                var hostText = intro;
                if (resolution.HostReleaseAmount > 0)
                    hostText += $" {resolution.HostReleaseAmount:N2} {currency} of the rent was released to you.";
                if (resolution.DepositCapturedAmount > 0)
                    hostText += $" {resolution.DepositCapturedAmount:N2} {currency} from the deposit was credited to you.";

                _notifications.Notify(parties.GuestId, NotificationType.DisputeResolved,
                    "Dispute " + outcome, guestText, link).GetAwaiter().GetResult();
                _notifications.Notify(parties.HostId, NotificationType.DisputeResolved,
                    "Dispute " + outcome, hostText, link).GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }
        }

        private static (bool Ok, string Message) ValidateDecision(DisputeDetailsViewModel details, ResolveViewModel model)
        {
            if (!ResolutionDecision.All.Contains(model.Decision))
                return (false, "Choose a valid decision");

            if (string.IsNullOrWhiteSpace(model.AdminNotes))
                return (false, "Admin notes are required");

            var refund = Round(model.GuestRefundAmount);
            var release = Round(model.HostReleaseAmount);
            var captured = Round(model.DepositCapturedAmount);
            var rental = Round(details.RentalAmount);
            var remaining = Round(details.DepositRemaining);

            if (refund < 0 || release < 0 || captured < 0)
                return (false, "Amounts cannot be negative");

            if (details.DisputeType == DisputeType.CheckInIssue)
            {
                if (captured != 0)
                    return (false, "A check-in issue cannot capture from the deposit");

                if (refund + release != rental)
                    return (false, $"Guest refund + host release must equal the rental amount ({rental:N2} {details.Currency})");

                if (model.Decision == ResolutionDecision.Rejected && (refund != 0 || release != rental))
                    return (false, "A rejected check-in issue means refund 0 and the full rent released to the host");
            }
            else 
            {
                if (refund != 0 || release != 0)
                    return (false, "A damage claim has no guest refund and no rent release");

                if (captured > remaining)
                    return (false, $"The captured amount cannot exceed the remaining deposit ({remaining:N2} {details.Currency})");

                var claimed = Round(details.ClaimedAmount ?? 0m);
                if (captured > claimed)
                    return (false, $"The captured amount cannot exceed the host's claim ({claimed:N2} {details.Currency})");

                if (model.Decision == ResolutionDecision.Rejected && captured != 0)
                    return (false, "A rejected damage claim must capture 0 (the full deposit is released)");
            }

            return (true, string.Empty);
        }

        private static (bool Ok, string Message, DateTime? Start, DateTime? End) ValidateBlockDates(
            DisputeDetailsViewModel details, ResolveViewModel model)
        {
            if (!model.BlockStartDate.HasValue && !model.BlockEndDate.HasValue)
                return (true, string.Empty, null, null);

            if (!model.BlockStartDate.HasValue || !model.BlockEndDate.HasValue)
                return (false, "Enter both block dates, or leave both empty", null, null);

            if (details.DisputeType != DisputeType.CheckInIssue)
                return (false, "Block dates are only for check-in issues", null, null);

            if (model.BlockStartDate.Value >= model.BlockEndDate.Value)
                return (false, "The block start date must be before the end date", null, null);

            // The form dates are treated as UTC (everything is stored in UTC).
            var start = DateTime.SpecifyKind(model.BlockStartDate.Value, DateTimeKind.Utc);
            var end = DateTime.SpecifyKind(model.BlockEndDate.Value, DateTimeKind.Utc);
            return (true, string.Empty, start, end);
        }

        private static decimal Round(decimal value)
            => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
