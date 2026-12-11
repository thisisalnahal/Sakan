using Microsoft.AspNetCore.Identity;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Profiles;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class UserProfileService : IUserProfileService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPaymentMethodRepo _payments;
        private readonly IReviewQueryService _reviews;

        public UserProfileService(
            UserManager<ApplicationUser> userManager,
            IPaymentMethodRepo payments,
            IReviewQueryService reviews)
        {
            _userManager = userManager;
            _payments = payments;
            _reviews = reviews;
        }

        public async Task<(bool Success, string Message, UserEligibilityVM? Data)> GetEligibility(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return (false, "User not found.", null);

                var isGuest = await _userManager.IsInRoleAsync(user, Roles.Guest);
                var isHost = await _userManager.IsInRoleAsync(user, Roles.Host);

                var vm = new UserEligibilityVM
                {
                    IsActive = user.IsActive,
                    IsIdentityVerified = user.IdentityVerifiedAt != null,
                    Gender = user.Gender,
                    CanBook = user.IsActive && isGuest,
                    CanHost = user.IsActive && isHost
                };

                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, null);
            }
        }

        public async Task<(bool Success, string Message, PublicProfileVM? Data)> GetPublicProfile(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return (false, "Profile not found.", null);

                // A rating problem must not hide the profile: show "no ratings yet" instead.
                var rating = await _reviews.GetUserRating(userId);

                var vm = new PublicProfileVM
                {
                    UserId = user.Id,
                    DisplayName = user.DisplayName,
                    ProfileImageKey = user.ProfileImageKey,
                    IsIdentityVerified = user.IdentityVerifiedAt != null,
                    MemberSince = user.CreatedAt.HasValue
                        ? EgyptTime.ToCairo(user.CreatedAt.Value).ToString("MMMM yyyy")
                        : "-",
                    Rating = rating.Success && rating.Data != null ? rating.Data : new RatingVM()
                };

                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, null);
            }
        }

        public Task<(bool Success, string Message, int? Data)> GetDefaultPaymentMethodId(string userId)
        {
            var (ok, message, list) = _payments.GetByUser(userId, true);
            if (!ok)
                return Task.FromResult<(bool, string, int?)>((false, message, null));

            var now = DateTime.UtcNow;
            var usable = list.FirstOrDefault(m => m.IsDefault && !IsExpired(m, now));

            if (usable == null)
                return Task.FromResult<(bool, string, int?)>((true, "No usable default payment method.", null));

            return Task.FromResult<(bool, string, int?)>((true, "", usable.Id));
        }

        private static bool IsExpired(PaymentMethod method, DateTime now)
        {
            return method.ExpiryMonth.HasValue && method.ExpiryYear.HasValue
                   && (method.ExpiryYear.Value < now.Year
                       || (method.ExpiryYear.Value == now.Year && method.ExpiryMonth.Value < now.Month));
        }
    }
}
