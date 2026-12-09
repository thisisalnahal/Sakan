using Sakan.BLL.ModelVM.Profiles;
namespace Sakan.BLL.Service.Abstraction 

{ 
    public interface IUserProfileService 
    {
        Task<(bool Success, string Message, UserEligibilityVM? Data)> GetEligibility(string userId);
        Task<(bool Success, string Message, PublicProfileVM? Data)> GetPublicProfile(string userId);
        Task<(bool Success, string Message, int? Data)> GetDefaultPaymentMethodId(string userId);
    }
}
