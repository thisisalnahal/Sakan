using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> Register(RegisterVM vm);

        Task<(bool Success, string Message, bool IsAdmin)> Login(LoginVM vm);

        Task<(bool Success, string Message)> BecomeHost(string userId);

        Task Logout();
    }
}
