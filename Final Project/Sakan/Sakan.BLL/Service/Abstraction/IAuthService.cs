using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> Register(RegisterVM vm);

        // RequiresEmailVerification = true means the password was right but the email isn't verified yet
        // (a fresh code has been sent and the caller should send the user to the verify page).
        Task<(bool Success, string Message, bool IsAdmin, bool RequiresEmailVerification)> Login(LoginVM vm);

        Task<(bool Success, string Message)> BecomeHost(string userId);

        Task Logout();

        // ----- Email verification -----
        Task<(bool Success, string Message)> ResendVerificationCode(string email);
        Task<(bool Success, string Message)> VerifyEmail(string email, string code);

        // ----- Forgot password -----
        // Always reports success so the response doesn't reveal whether the email is registered.
        Task<(bool Success, string Message)> SendPasswordResetCode(string email);
        Task<(bool Success, string Message)> CheckPasswordResetCode(string email, string code);
        Task<(bool Success, string Message)> ResetPassword(ResetPasswordVM vm);
    }
}
