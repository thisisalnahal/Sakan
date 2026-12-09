using Sakan.BLL.ModelVM.Profiles;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class UserProfileService : IUserProfileService
    {
        public Task<(bool Success, string Message, UserEligibilityVM? Data)> GetEligibility(string userId)
        {
            return Task.FromResult<(bool, string, UserEligibilityVM?)>((false, "Not implemented yet", null));
        }

        public Task<(bool Success, string Message, PublicProfileVM? Data)> GetPublicProfile(string userId)
        {
            return Task.FromResult<(bool, string, PublicProfileVM?)>((false, "Not implemented yet", null));
        }

        public Task<(bool Success, string Message, int? Data)> GetDefaultPaymentMethodId(string userId)
        {
            return Task.FromResult<(bool, string, int?)>((false, "Not implemented yet", null));
        }
    }
}
