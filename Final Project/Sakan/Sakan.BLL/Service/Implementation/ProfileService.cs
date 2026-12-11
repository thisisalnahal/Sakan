using Microsoft.AspNetCore.Identity;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ProfileService : IProfileService
    {
        private readonly IApplicationUserRepo _users;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IFileStorageService _files;
        private readonly IReviewQueryService _reviews;

        public ProfileService(
            IApplicationUserRepo users,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IFileStorageService files,
            IReviewQueryService reviews)
        {
            _users = users;
            _userManager = userManager;
            _signInManager = signInManager;
            _files = files;
            _reviews = reviews;
        }

        public async Task<(bool Success, string Message, ProfileVM? Data)> GetMine(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return (false, "User not found.", null);

                var roles = await _userManager.GetRolesAsync(user);

                // A rating problem must not break the profile page: show "no ratings yet" instead.
                var rating = await _reviews.GetUserRating(userId);

                var vm = new ProfileVM
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    DisplayName = user.DisplayName,
                    Email = user.Email ?? "",
                    PhoneNumber = string.IsNullOrWhiteSpace(user.PhoneNumber) ? "-" : user.PhoneNumber,
                    Gender = user.Gender?.ToString() ?? "-",
                    HasPhoto = !string.IsNullOrEmpty(user.ProfileImageKey),
                    IsVerified = user.IdentityVerifiedAt != null,
                    VerifiedAt = EgyptTime.Format(user.IdentityVerifiedAt),
                    MemberSince = EgyptTime.Format(user.CreatedAt),
                    Roles = roles.ToList(),
                    Rating = rating.Success && rating.Data != null ? rating.Data : new RatingVM()
                };

                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, EditProfileVM? Data) GetForEdit(string userId)
        {
            var (ok, message, user) = _users.GetById(userId);
            if (!ok || user == null)
                return (false, message, null);

            var vm = new EditProfileVM
            {
                UserId = user.Id,
                FullName = user.FullName,
                DisplayName = user.DisplayName,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                IsVerified = user.IdentityVerifiedAt != null,
                HasPhoto = !string.IsNullOrEmpty(user.ProfileImageKey)
            };

            return (true, "", vm);
        }

        public async Task<(bool Success, string Message)> Update(string userId, EditProfileVM vm)
        {
            try
            {
                var (ok, message, user) = _users.GetById(userId);
                if (!ok || user == null)
                    return (false, message);

                var genderChanged = vm.Gender != user.Gender;
                var verificationReset = genderChanged && user.IdentityVerifiedAt != null;

                user.FullName = vm.FullName.Trim();
                user.DisplayName = vm.DisplayName.Trim();
                user.PhoneNumber = string.IsNullOrWhiteSpace(vm.PhoneNumber) ? null : vm.PhoneNumber.Trim();
                user.Gender = vm.Gender;

                // Changing the gender cancels the identity verification (it was checked against the old one).
                if (genderChanged)
                    user.IdentityVerifiedAt = null;

                user.ModifiedAt = DateTime.UtcNow;
                user.ModifiedBy = userId;

                var result = _users.Update(user);
                if (!result.Success)
                    return result;

                // Rebuild the cookie so the new display name shows up at once.
                var tracked = await _userManager.FindByIdAsync(userId);
                if (tracked != null)
                    await _signInManager.RefreshSignInAsync(tracked);

                return (true, verificationReset
                    ? "Profile updated. Your gender changed, so your identity verification was reset."
                    : "Profile updated.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public (bool Success, string Message) SetPhoto(string userId, Stream content, string fileName, long length)
        {
            var problem = UploadRules.CheckImage(fileName, length);
            if (problem != null)
                return (false, problem);

            var (ok, message, user) = _users.GetById(userId);
            if (!ok || user == null)
                return (false, message);

            var saved = _files.Save(content, fileName, "profiles");
            if (!saved.Success)
                return (false, saved.Message);

            var oldKey = user.ProfileImageKey;
            user.ProfileImageKey = saved.StorageKey;
            user.ModifiedAt = DateTime.UtcNow;
            user.ModifiedBy = userId;

            var result = _users.Update(user);
            if (!result.Success)
            {
                _files.Delete(saved.StorageKey);
                return result;
            }

            if (!string.IsNullOrEmpty(oldKey))
                _files.Delete(oldKey);

            return (true, "Photo updated.");
        }

        public (bool Success, string Message) RemovePhoto(string userId)
        {
            var (ok, message, user) = _users.GetById(userId);
            if (!ok || user == null)
                return (false, message);

            if (string.IsNullOrEmpty(user.ProfileImageKey))
                return (false, "You have no photo to remove.");

            var oldKey = user.ProfileImageKey;
            user.ProfileImageKey = null;
            user.ModifiedAt = DateTime.UtcNow;
            user.ModifiedBy = userId;

            var result = _users.Update(user);
            if (!result.Success)
                return result;

            _files.Delete(oldKey);
            return (true, "Photo removed.");
        }

        public (bool Success, string Message, string StorageKey) GetPhotoKey(string userId)
        {
            var (ok, _, user) = _users.GetById(userId);
            if (!ok || user == null || !user.IsActive || string.IsNullOrEmpty(user.ProfileImageKey))
                return (false, "No photo.", string.Empty);

            return (true, "", user.ProfileImageKey);
        }

    }
}