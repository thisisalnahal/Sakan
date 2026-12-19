using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Dispute;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class DisputeService : IDisputeService
    {
        private readonly IDisputeRepository _disputeRepo;
        private readonly IAuditService _auditService;
        private readonly IDisputeEvidenceRepository _evidenceRepo;
        private readonly IFileStorageService _fileStorage;
        private readonly INotificationService _notifications;

        public DisputeService(
            IDisputeRepository disputeRepo,
            IAuditService auditService,
            IDisputeEvidenceRepository evidenceRepo,
            IFileStorageService fileStorage,
            INotificationService notifications)
        {
            _disputeRepo = disputeRepo;
            _auditService = auditService;
            _evidenceRepo = evidenceRepo;
            _fileStorage = fileStorage;
            _notifications = notifications;
        }

        public (bool Success, string Message, List<DisputeListItemViewModel> Items, int TotalCount) GetPaged(
            DisputeStatus? status, DisputeType? type, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var (hasError, message, disputes, total) = _disputeRepo.GetPaged(status, type, page, pageSize);

            if (hasError || disputes == null)
                return (false, message ?? "Could not load disputes", new List<DisputeListItemViewModel>(), 0);

            var items = disputes
                .Select(d => new DisputeListItemViewModel
                {
                    Id = d.Id,
                    BookingId = d.BookingId,
                    DisputeType = d.DisputeType,
                    Category = d.Category,
                    Status = d.Status,
                    ReportedByName = NameOf(d.ReportedBy),
                    ClaimedAmount = d.ClaimedAmount,
                    CreatedAt = d.CreatedAt,
                    ReviewDueAt = d.ReviewDueAt
                })
                .ToList();

            return (true, "OK", items, total);
        }

        public (bool Success, string Message, DisputeDetailsViewModel? Item) GetById(int id)
        {
            var (hasError, message, dispute) = _disputeRepo.GetById(id);

            if (hasError || dispute == null)
                return (false, message ?? "Dispute not found", null);

            var booking = dispute.Booking;
            var host = booking?.Listing?.RentalUnit?.Property?.Host;

            // Deposit: read by BookingId. If the booking has no deposit row yet, use the amount snapshot on the booking.
            decimal depositAmount = booking?.SecurityDepositAmount ?? 0m;
            decimal depositCaptured = 0m;
            var (depositError, _, amount, captured) = _disputeRepo.GetDepositAmounts(dispute.BookingId);
            if (!depositError && amount.HasValue)
            {
                depositAmount = amount.Value;
                depositCaptured = captured ?? 0m;
            }

            var vm = new DisputeDetailsViewModel
            {
                Id = dispute.Id,
                DisputeType = dispute.DisputeType,
                Category = dispute.Category,
                Status = dispute.Status,
                Description = dispute.Description,
                ClaimedAmount = dispute.ClaimedAmount,
                CounterpartyResponse = dispute.CounterpartyResponse,
                RespondedAt = dispute.RespondedAt,
                CreatedAt = dispute.CreatedAt,
                ReviewDueAt = dispute.ReviewDueAt,
                ReportedByName = NameOf(dispute.ReportedBy),
                ReportedByRole = booking != null && dispute.ReportedById == booking.GuestId ? "Guest" : "Host",

                BookingId = dispute.BookingId,
                RentalUnitId = booking?.Listing?.RentalUnitId ?? 0,
                ListingTitle = booking?.Listing?.Title ?? string.Empty,
                GuestName = NameOf(booking?.Guest),
                HostName = NameOf(host),
                CheckIn = booking?.CheckIn ?? default,
                CheckOut = booking?.CheckOut ?? default,
                Currency = booking?.Currency ?? string.Empty,

                RentalAmount = booking?.RentalAmount ?? 0m,
                DepositAmount = depositAmount,
                DepositCapturedAmount = depositCaptured
            };

            if (dispute.Resolution != null)
            {
                vm.Resolution = new DisputeResolutionViewModel
                {
                    Decision = dispute.Resolution.Decision,
                    GuestRefundAmount = dispute.Resolution.GuestRefundAmount,
                    HostReleaseAmount = dispute.Resolution.HostReleaseAmount,
                    DepositCapturedAmount = dispute.Resolution.DepositCapturedAmount,
                    AdminNotes = dispute.Resolution.AdminNotes,
                    ResolvedAt = dispute.Resolution.ResolvedAt
                };
            }

            vm.Evidences = dispute.Evidences
                .OrderBy(e => e.UploadedAt)
                .Select(e => new DisputeEvidenceViewModel
                {
                    Id = e.Id,
                    FileName = e.FileName,
                    ContentType = e.ContentType,
                    FileSizeBytes = e.FileSizeBytes,
                    UploadedAt = e.UploadedAt
                })
                .ToList();

            return (true, "OK", vm);
        }

        public (bool Success, string Message) TakeForReview(int id, string adminId)
        {
            if (string.IsNullOrWhiteSpace(adminId))
                return (false, "Admin id is required");

            var (hasError, message, dispute) = _disputeRepo.GetById(id);

            if (hasError || dispute == null)
                return (false, message ?? "Dispute not found");

            if (dispute.Status != DisputeStatus.Open)
                return (false, "Only an open dispute can be taken for review");

            dispute.Status = DisputeStatus.UnderReview;

            var (editError, editMessage) = _disputeRepo.Edit(dispute, id);
            if (editError)
                return (false, editMessage ?? "Could not update the dispute");

            _auditService.Log(adminId, "TakeForReview", "Dispute", id.ToString(), "Dispute moved to UnderReview");

            try
            {
                _notifications.Notify(dispute.ReportedById, NotificationType.DisputeOpened,
                    "Your report is under review",
                    $"An admin started reviewing dispute #{id} on booking #{dispute.BookingId}.",
                    $"/Reports/Details/{id}").GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }

            return (true, "Dispute is now under review");
        }

        public (bool Success, string Message, Stream? Data, string ContentType, string FileName) OpenEvidence(int evidenceId)
        {
            var (hasError, message, evidence) = _evidenceRepo.GetById(evidenceId);

            if (hasError || evidence == null)
                return (false, message ?? "Evidence not found", null, string.Empty, string.Empty);

            var (opened, openMessage, data) = _fileStorage.Open(evidence.StorageKey);
            if (!opened || data == null)
                return (false, openMessage, null, string.Empty, string.Empty);

            return (true, "OK", data, evidence.ContentType, evidence.FileName);
        }

        private static string NameOf(ApplicationUser? user)
        {
            if (user == null) return string.Empty;
            return string.IsNullOrWhiteSpace(user.DisplayName) ? user.FullName : user.DisplayName;
        }
    }
}
