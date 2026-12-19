using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;
using VStatus = Sakan.DAL.Enums.IdentityVerification.Status;

namespace Sakan.BLL.Service.Implementation
{
    internal class VerificationAdminService : IVerificationAdminService
    {
        private const int PageSize = 10;
        private readonly IIdentityVerificationRepo _verifications;
        private readonly IApplicationUserRepo _users;
        private readonly IAuditService _audit;
        private readonly INotificationService _notifications;

        public VerificationAdminService(IIdentityVerificationRepo verifications, IApplicationUserRepo users, IAuditService audit,
            INotificationService notifications)
        {
            _verifications = verifications;
            _users = users;
            _audit = audit;
            _notifications = notifications;
        }

        public (bool Success, string Message, GetAllVerificationsVM Data) GetAll(string? status, int page)
        {
            var vm = new GetAllVerificationsVM { Status = status };
            VStatus? filter = null;
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                if (!Enum.TryParse<VStatus>(status, true, out var parsed)) return (false, "Unknown status.", vm);
                filter = parsed;
            }
            if (page < 1) page = 1;
            var (ok, message, list, total) = _verifications.GetPaged(filter, page, PageSize);
            if (!ok) return (false, message, vm);
            foreach (var v in list)
            {
                vm.Items.Add(new VerificationRowVM
                {
                    Id = v.Id,
                    FullName = v.User.FullName,
                    Email = v.User.Email ?? "",
                    Gender = v.User.Gender?.ToString() ?? "-",
                    DocumentType = v.DocumentType.ToString(),
                    Status = v.Status.ToString(),
                    SubmittedAt = EgyptTime.Format(v.SubmittedAt)
                });
            }
            vm.Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total };
            return (true, "", vm);
        }

        public (bool Success, string Message, GetVerificationVM? Data) GetById(int id)
        {
            var (ok, message, v) = _verifications.GetById(id);
            if (!ok || v == null) return (false, message, null);
            return (true, "", new GetVerificationVM
            {
                Id = v.Id,
                UserId = v.UserId,
                FullName = v.User.FullName,
                DisplayName = v.User.DisplayName,
                Email = v.User.Email ?? "",
                Gender = v.User.Gender?.ToString() ?? "-",
                DocumentType = v.DocumentType.ToString(),
                Status = v.Status.ToString(),
                IsPending = v.Status == VStatus.Pending,
                HasBackImage = !string.IsNullOrEmpty(v.BackImageKey),
                SubmittedAt = EgyptTime.Format(v.SubmittedAt),
                ReviewedAt = EgyptTime.Format(v.ReviewedAt),
                RejectionReason = v.RejectionReason
            });
        }

        public (bool Success, string Message, string StorageKey) GetDocumentKey(int id, string side)
        {
            var (ok, message, v) = _verifications.GetById(id);
            if (!ok || v == null) return (false, message, string.Empty);
            var key = side == "back" ? v.BackImageKey : v.FrontImageKey;
            if (string.IsNullOrEmpty(key)) return (false, "This document has no such image.", string.Empty);
            return (true, "", key);
        }

        public (bool Success, string Message) Approve(int id, string adminId)
        {
            var (ok, message, v) = _verifications.GetById(id);
            if (!ok || v == null) return (false, message);
            if (v.Status != VStatus.Pending) return (false, "This request was already reviewed.");
            var (userOk, userMessage, user) = _users.GetById(v.UserId);
            if (!userOk || user == null) return (false, userMessage);
            user.IdentityVerifiedAt = DateTime.UtcNow;
            user.ModifiedAt = DateTime.UtcNow;
            user.ModifiedBy = adminId;
            var userResult = _users.Update(user);
            if (!userResult.Success) return (false, userResult.Message);
            v.Status = VStatus.Approved;
            v.ReviewedAt = DateTime.UtcNow;
            v.ReviewedById = adminId;
            v.RejectionReason = null;
            var result = _verifications.Update(v);
            if (!result.Success) return (false, "The user was verified but the request was not closed. Press Approve again. " + result.Message);
            _audit.Log(adminId, "ApproveVerification", "IdentityVerification", id.ToString(), user.Email);
            Push(v.UserId, NotificationType.VerificationApproved,
                "Identity verified",
                "Your identity was verified. Your profile now shows the verified badge.");
            return (true, "Verification approved.");
        }

        public (bool Success, string Message) Reject(RejectVerificationVM vm, string adminId)
        {
            var (ok, message, v) = _verifications.GetById(vm.Id);
            if (!ok || v == null) return (false, message);
            if (v.Status != VStatus.Pending) return (false, "This request was already reviewed.");
            var note = vm.Note?.Trim();
            var reason = vm.Reason == "Other" ? note ?? "" : string.IsNullOrEmpty(note) ? vm.Reason : vm.Reason + ": " + note;
            if (string.IsNullOrWhiteSpace(reason)) return (false, "Please write a reason.");
            if (reason.Length > 500) reason = reason.Substring(0, 500);
            v.Status = VStatus.Rejected;
            v.ReviewedAt = DateTime.UtcNow;
            v.ReviewedById = adminId;
            v.RejectionReason = reason;
            var result = _verifications.Update(v);
            if (!result.Success) return (false, result.Message);
            _audit.Log(adminId, "RejectVerification", "IdentityVerification", vm.Id.ToString(), reason);
            Push(v.UserId, NotificationType.VerificationRejected,
                "Identity verification rejected",
                $"Your verification request was rejected: {reason}. You can submit it again with corrected documents.");
            return (true, "Verification rejected.");
        }

        private void Push(string userId, NotificationType type, string title, string message)
        {
            try { _notifications.Notify(userId, type, title, message, "/Verification").GetAwaiter().GetResult(); }
            catch (Exception) { /* Notifications are best effort. */ }
        }
    }
}
