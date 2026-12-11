using Microsoft.AspNetCore.Identity;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;

namespace Sakan.BLL.Service.Implementation
{
    internal class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<(bool Success, string Message)> Register(RegisterVM vm)
        {
            try
            {
                if (vm.Role != Roles.Guest && vm.Role != Roles.Host)
                    return (false, "Please choose a valid account type.");

                var existing = await _userManager.FindByEmailAsync(vm.Email);
                if (existing != null)
                    return (false, "This email is already registered.");

                var user = new ApplicationUser
                {
                    UserName = vm.Email,
                    Email = vm.Email,
                    FullName = vm.FullName.Trim(),
                    DisplayName = vm.DisplayName.Trim(),
                    Gender = vm.Gender,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await _userManager.CreateAsync(user, vm.Password);
                if (!created.Succeeded)
                    return (false, string.Join(" ", created.Errors.Select(e => e.Description)));

                if (vm.Role == Roles.Host)
                {
                    var guestRoleAdded = await _userManager.AddToRoleAsync(user, Roles.Guest);
                    if (!guestRoleAdded.Succeeded)
                    {
                        await _userManager.DeleteAsync(user);
                        return (false, "Could not set up the Guest role. Please try again.");
                    }
                }

                var roleAdded = await _userManager.AddToRoleAsync(user, vm.Role);
                if (!roleAdded.Succeeded)
                {
                    await _userManager.DeleteAsync(user);
                    return (false, "Could not set up the account type. Please try again.");
                }

                return (true, "Account created. You can log in now.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public async Task<(bool Success, string Message, bool IsAdmin)> Login(LoginVM vm)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(vm.Email);
                if (user == null)
                    return (false, "Invalid email or password.", false);

                if (!await _userManager.CheckPasswordAsync(user, vm.Password))
                    return (false, "Invalid email or password.", false);

                if (!user.IsActive)
                    return (false, "This account is deactivated. Please contact support.", false);

                var result = await _signInManager.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: false);
                if (!result.Succeeded)
                    return (false, "Invalid email or password.", false);

                var isAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin);
                return (true, "", isAdmin);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, false);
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

                var result = await _userManager.AddToRoleAsync(user, Roles.Host);
                if (!result.Succeeded)
                    return (false, string.Join(" ", result.Errors.Select(e => e.Description)));

                // Rebuild the sign-in cookie so the new role works at once, with no log out.
                await _signInManager.RefreshSignInAsync(user);

                return (true, "You are now a host. You can start adding your places.");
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
    }
}
