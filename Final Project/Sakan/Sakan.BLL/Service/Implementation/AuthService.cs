using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITransactionManager _transactions;
        private readonly IOtpService _otp;
        private readonly IEmailService _email;
        private readonly ILogger<AuthService> _logger;
        private readonly IdentityOptions _identityOptions;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITransactionManager transactions,
            IOtpService otp,
            IEmailService email,
            ILogger<AuthService> logger,
            IOptions<IdentityOptions> identityOptions)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _transactions = transactions;
            _otp = otp;
            _email = email;
            _logger = logger;
            _identityOptions = identityOptions.Value;
        }

        public async Task<(bool Success, string Message)> Register(RegisterVM vm)
        {
            try
            {
                if (vm.Role != Roles.Guest && vm.Role != Roles.Host)
                    return (false, "Please choose a valid account type.");

                var existing = await _userManager.FindByEmailAsync(vm.Email);
                if (existing != null)
                {
                    return existing.EmailConfirmed
                        ? (false, "This email is already registered.")
                        : (false, "This email is already registered but not verified yet. Log in to get a new verification code, or use \"Forgot your password?\".");
                }

                ApplicationUser user;
                using (var transaction = _transactions.Begin())
                {
                    user = new ApplicationUser
                    {
                        UserName = vm.Email,
                        Email = vm.Email,
                        EmailConfirmed = false,
                        FullName = vm.FullName.Trim(),
                        DisplayName = vm.DisplayName.Trim(),
                        Gender = vm.Gender,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var created = await _userManager.CreateAsync(user, vm.Password);
                    if (!created.Succeeded)
                    {
                        transaction.Rollback();
                        return (false, string.Join(" ", created.Errors.Select(e => e.Description)));
                    }

                    if (vm.Role == Roles.Host)
                    {
                        var guestRoleAdded = await _userManager.AddToRoleAsync(user, Roles.Guest);
                        if (!guestRoleAdded.Succeeded)
                        {
                            transaction.Rollback();
                            return (false, "Could not set up the Guest role. Please try again.");
                        }
                    }

                    var roleAdded = await _userManager.AddToRoleAsync(user, vm.Role);
                    if (!roleAdded.Succeeded)
                    {
                        transaction.Rollback();
                        return (false, "Could not set up the account type. Please try again.");
                    }

                    transaction.Commit();
                }

                // Account exists now; send the code after the commit so a mail failure can't undo the sign-up.
                var (sent, sendMessage) = await SendCode(user, OtpPurpose.EmailVerification);
                return (true, sent
                    ? "Account created. " + sendMessage
                    : "Account created, but we couldn't send the verification email. Press \"Resend code\" to try again.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public async Task<(bool Success, string Message, bool IsAdmin, bool RequiresEmailVerification)> Login(LoginVM vm)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(vm.Email);
                if (user == null)
                    return (false, "Invalid email or password.", false, false);

                // Check the password through the sign-in manager, not UserManager.CheckPasswordAsync:
                // only this path records the failed attempt, so Identity's lockout can fire. It does
                // not sign the user in; the cookie is issued below once the account passes the gates.
                var check = await _signInManager.CheckPasswordSignInAsync(user, vm.Password, lockoutOnFailure: true);

                if (check.IsLockedOut)
                {
                    _logger.LogWarning("Login refused for {Email}: the account is locked out after repeated failed attempts", vm.Email);
                    return (false, LockedOutMessage(), false, false);
                }

                if (!check.Succeeded)
                    return (false, "Invalid email or password.", false, false);

                if (!user.IsActive)
                    return (false, "This account is deactivated. Please contact support.", false, false);

                if (!user.EmailConfirmed)
                {
                    var (_, sendMessage) = await SendCode(user, OtpPurpose.EmailVerification);
                    return (false, "Please verify your email first. " + sendMessage, false, true);
                }

                await _signInManager.SignInAsync(user, isPersistent: vm.RememberMe);

                var isAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin);
                return (true, "", isAdmin, false);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, false, false);
            }
        }

        public async Task<(bool Success, string Message)> BecomeHost(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return (false, "Account not found.");

                if (await _userManager.IsInRoleAsync(user, Roles.Host))
                    return (false, "You are already a host.");

                using var transaction = _transactions.Begin();
                if (!await _userManager.IsInRoleAsync(user, Roles.Guest))
                {
                    var guestResult = await _userManager.AddToRoleAsync(user, Roles.Guest);
                    if (!guestResult.Succeeded)
                    {
                        transaction.Rollback();
                        return (false, string.Join(" ", guestResult.Errors.Select(e => e.Description)));
                    }
                }

                var hostResult = await _userManager.AddToRoleAsync(user, Roles.Host);
                if (!hostResult.Succeeded)
                {
                    transaction.Rollback();
                    return (false, string.Join(" ", hostResult.Errors.Select(e => e.Description)));
                }

                transaction.Commit();
                await _signInManager.SignOutAsync();

                return (true, "You are now a host. Log out and log in again to refresh your permissions.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public async Task Logout()
        {
            await _signInManager.SignOutAsync();
        }

        // ---------------------------------------------------------------- Email verification

        public async Task<(bool Success, string Message)> ResendVerificationCode(string email)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                // Same answer whether or not the account exists / is already verified.
                if (user == null || user.EmailConfirmed || !user.IsActive)
                    return (true, $"If this email needs verification, we sent a 6-digit code to {email}.");

                return await SendCode(user, OtpPurpose.EmailVerification);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ResendVerificationCode failed");
                return (false, "Something went wrong. Please try again.");
            }
        }

        public async Task<(bool Success, string Message)> VerifyEmail(string email, string code)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                    return (false, "That code is incorrect or has expired.");

                if (user.EmailConfirmed)
                    return (true, "Your email is already verified. You can log in.");

                var result = await _otp.VerifyAsync(user, OtpPurpose.EmailVerification, code, consume: true);
                if (result != OtpResult.Valid)
                    return (false, Describe(result));

                user.EmailConfirmed = true;
                var updated = await _userManager.UpdateAsync(user);
                if (!updated.Succeeded)
                    return (false, "We couldn't verify your email. Please try again.");

                return (true, "Email verified. You can log in now.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "VerifyEmail failed");
                return (false, "Something went wrong. Please try again.");
            }
        }

        // ---------------------------------------------------------------- Forgot password

        public async Task<(bool Success, string Message)> SendPasswordResetCode(string email)
        {
            const string generic = "If an account exists for this email, we sent a 6-digit code to it.";

            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user != null && user.IsActive)
                {
                    var (sent, message) = await SendCode(user, OtpPurpose.PasswordReset);
                    if (!sent)
                        _logger.LogWarning("Password reset code not sent for {Email}: {Message}", email, message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendPasswordResetCode failed");
            }

            return (true, generic);
        }

        public async Task<(bool Success, string Message)> CheckPasswordResetCode(string email, string code)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null || !user.IsActive)
                    return (false, "That code is incorrect or has expired.");

                var result = await _otp.VerifyAsync(user, OtpPurpose.PasswordReset, code, consume: false);
                return result == OtpResult.Valid ? (true, "") : (false, Describe(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CheckPasswordResetCode failed");
                return (false, "Something went wrong. Please try again.");
            }
        }

        public async Task<(bool Success, string Message)> ResetPassword(ResetPasswordVM vm)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(vm.Email);
                if (user == null || !user.IsActive)
                    return (false, "That code is incorrect or has expired.");

                // Check without consuming so a too-weak password doesn't burn the code.
                var check = await _otp.VerifyAsync(user, OtpPurpose.PasswordReset, vm.Code, consume: false);
                if (check != OtpResult.Valid)
                    return (false, Describe(check));

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var reset = await _userManager.ResetPasswordAsync(user, token, vm.NewPassword);
                if (!reset.Succeeded)
                    return (false, string.Join(" ", reset.Errors.Select(e => e.Description)));

                await _otp.RevokeAsync(user, OtpPurpose.PasswordReset);

                // Receiving the code proves the person owns the mailbox, so the email counts as verified.
                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    await _userManager.UpdateAsync(user);
                }

                return (true, "Your password has been changed. You can log in now.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ResetPassword failed");
                return (false, "Something went wrong. Please try again.");
            }
        }

        // ---------------------------------------------------------------- helpers

        private string LockedOutMessage()
        {
            var minutes = (int)Math.Ceiling(_identityOptions.Lockout.DefaultLockoutTimeSpan.TotalMinutes);
            return $"Too many failed login attempts, so this account is locked for {minutes} minutes. "
                + "Try again later, or use \"Forgot your password?\" to reset your password.";
        }

        private async Task<(bool Success, string Message)> SendCode(ApplicationUser user, string purpose)
        {
            var (code, wait) = await _otp.IssueAsync(user, purpose);
            if (code == null)
                return (false, $"Please wait {wait} seconds before asking for a new code.");

            var template = purpose == OtpPurpose.PasswordReset
                ? EmailTemplates.PasswordResetCode(user.DisplayName)
                : EmailTemplates.VerificationCode(user.DisplayName);

            var subject = purpose == OtpPurpose.PasswordReset
                ? "Your Sakan password reset code"
                : "Your Sakan verification code";

            try
            {
                await _email.SendAsync(user.Email!, subject, EmailTemplates.Fill(template, code));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not send {Purpose} email to {Email}", purpose, user.Email);
                await _otp.RevokeAsync(user, purpose);   // let the user retry immediately
                return (false, "We couldn't send the email right now. Please try again in a moment.");
            }

            return (true, $"We sent a 6-digit code to {user.Email}.");
        }

        private static string Describe(OtpResult result) => result switch
        {
            OtpResult.Invalid => "That code is incorrect.",
            OtpResult.Expired => "That code has expired. Please request a new one.",
            OtpResult.TooManyAttempts => "Too many wrong attempts. Please request a new code.",
            _ => "No active code found. Please request a new one."
        };
    }
}
