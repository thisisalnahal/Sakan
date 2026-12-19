using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;
using VDocType = Sakan.DAL.Enums.IdentityVerification.DocumentType;
using VStatus = Sakan.DAL.Enums.IdentityVerification.Status;

namespace Sakan.BLL.Service.Implementation
{
    internal class MyVerificationService : IMyVerificationService
    {
        private readonly IIdentityVerificationRepo _verifications;
        private readonly IApplicationUserRepo _users;
        private readonly IFileStorageService _files;
        private readonly INotificationService _notifications;

        public MyVerificationService(
            IIdentityVerificationRepo verifications,
            IApplicationUserRepo users,
            IFileStorageService files,
            INotificationService notifications)
        {
            _verifications = verifications;
            _users = users;
            _files = files;
            _notifications = notifications;
        }

        public (bool Success, string Message, MyVerificationVM Data) GetStatus(string userId)
        {
            var vm = new MyVerificationVM();

            var (userOk, userMessage, user) = _users.GetById(userId);
            if (!userOk || user == null)
                return (false, userMessage, vm);

            vm.Gender = user.Gender?.ToString() ?? "-";
            vm.IsVerified = user.IdentityVerifiedAt != null;
            vm.VerifiedAt = EgyptTime.Format(user.IdentityVerifiedAt);

            var (found, _, latest) = _verifications.GetLatestByUser(userId);
            if (found && latest != null)
            {
                vm.HasRequest = true;
                vm.RequestId = latest.Id;
                vm.Status = latest.Status.ToString();
                vm.DocumentType = latest.DocumentType.ToString();
                vm.IsPending = latest.Status == VStatus.Pending;
                vm.HasBack = !string.IsNullOrEmpty(latest.BackImageKey);
                vm.SubmittedAt = EgyptTime.Format(latest.SubmittedAt);
                vm.ReviewedAt = EgyptTime.Format(latest.ReviewedAt);
                vm.RejectionReason = latest.RejectionReason;
            }

            vm.CanSubmit = !vm.IsVerified && !vm.IsPending;
            return (true, "", vm);
        }

        public (bool Success, string Message) Submit(string userId, string documentType,
            Stream front, string frontName, long frontLength,
            Stream? back, string? backName, long backLength)
        {
            if (!Enum.TryParse<VDocType>(documentType, true, out var type) || !Enum.IsDefined(type))
                return (false, "Please choose a document type.");

            var (userOk, userMessage, user) = _users.GetById(userId);
            if (!userOk || user == null)
                return (false, userMessage);

            if (user.IdentityVerifiedAt != null)
                return (false, "Your identity is already verified.");

            var frontProblem = UploadRules.CheckImage(frontName, frontLength);
            if (frontProblem != null)
                return (false, "Front image: " + frontProblem);

            var hasBack = back != null && backLength > 0;
            if (type == VDocType.NationalId && !hasBack)
                return (false, "Please add the back of your national ID.");

            if (hasBack)
            {
                var backProblem = UploadRules.CheckImage(backName ?? "", backLength);
                if (backProblem != null)
                    return (false, "Back image: " + backProblem);
            }

            var (found, _, latest) = _verifications.GetLatestByUser(userId);
            if (found && latest != null && latest.Status == VStatus.Pending)
                return (false, "You already have a pending verification request.");

            var savedFront = _files.Save(front, frontName, "identity");
            if (!savedFront.Success)
                return (false, savedFront.Message);

            string? backKey = null;
            if (hasBack)
            {
                var savedBack = _files.Save(back!, backName!, "identity");
                if (!savedBack.Success)
                {
                    _files.Delete(savedFront.StorageKey);
                    return (false, savedBack.Message);
                }

                backKey = savedBack.StorageKey;
            }

            var request = new IdentityVerification
            {
                UserId = userId,
                DocumentType = type,
                FrontImageKey = savedFront.StorageKey,
                BackImageKey = backKey,
                Status = VStatus.Pending,
                SubmittedAt = DateTime.UtcNow
            };

            var result = _verifications.Add(request);
            if (!result.Success)
            {
                _files.Delete(savedFront.StorageKey);
                if (backKey != null)
                    _files.Delete(backKey);

                return result;
            }

            try
            {
                var who = string.IsNullOrWhiteSpace(user.FullName) ? "A user" : user.FullName;
                _notifications.NotifyAdmins(NotificationType.VerificationRequested,
                    "New identity verification request",
                    $"{who} submitted identity documents and is waiting for a review.",
                    $"/AdminVerifications/Review/{request.Id}").GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }

            return (true, "Your documents were sent. We will review them soon.");
        }

        public (bool Success, string Message, string StorageKey) GetDocumentKey(string userId, int id, string side)
        {
            var (ok, message, request) = _verifications.GetById(id);
            if (!ok || request == null || request.UserId != userId)
                return (false, "Not found.", string.Empty);

            var key = side == "back" ? request.BackImageKey : request.FrontImageKey;
            if (string.IsNullOrEmpty(key))
                return (false, "Not found.", string.Empty);

            return (true, "", key);
        }
    }
}