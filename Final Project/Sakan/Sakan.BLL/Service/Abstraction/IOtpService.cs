using Sakan.DAL.Entities;

namespace Sakan.BLL.Service.Abstraction
{
    internal enum OtpResult
    {
        Valid,
        Invalid,
        Expired,
        TooManyAttempts,
        NotFound
    }

    internal static class OtpPurpose
    {
        public const string EmailVerification = "EmailVerification";
        public const string PasswordReset = "PasswordReset";
    }

    // One-time 6-digit codes. Only a hash of the code is stored (in AspNetUserTokens), never the code itself.
    internal interface IOtpService
    {
        // Returns the new code, or Code = null with WaitSeconds > 0 if a code was sent too recently.
        Task<(string? Code, int WaitSeconds)> IssueAsync(ApplicationUser user, string purpose);

        // consume = true deletes the code on success; consume = false only checks it.
        Task<OtpResult> VerifyAsync(ApplicationUser user, string purpose, string code, bool consume);

        Task RevokeAsync(ApplicationUser user, string purpose);
    }
}
