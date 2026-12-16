using Microsoft.AspNetCore.Identity;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class UserAdminService : IUserAdminService
    {
        private const int PageSize = 10;
        private static readonly string[] AllRoles = { Roles.Admin, Roles.Host, Roles.Guest };

        private readonly IApplicationUserRepo _users;
        private readonly IIdentityVerificationRepo _verifications;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditService _audit;

        public UserAdminService(IApplicationUserRepo users, IIdentityVerificationRepo verifications, UserManager<ApplicationUser> userManager, IAuditService audit)
        {
            _users = users;
            _verifications = verifications;
            _userManager = userManager;
            _audit = audit;
        }

        public async Task<(bool Success, string Message, GetAllUsersVM Data)> GetAll(string? term, bool? isActive, int page)
        {
            var vm = new GetAllUsersVM { Term = term, IsActive = isActive };
            try
            {
                if (page < 1) page = 1;
                var (ok, message, list, total) = _users.Search(term, isActive, page, PageSize);
                if (!ok) return (false, message, vm);

                foreach (var user in list)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    vm.Items.Add(new UserRowVM
                    {
                        Id = user.Id,
                        FullName = user.FullName,
                        DisplayName = user.DisplayName,
                        Email = user.Email ?? "",
                        RoleNames = roles.Count == 0 ? "-" : string.Join(", ", roles),
                        Status = user.IsActive ? "Active" : "Inactive",
                        IsVerified = user.IdentityVerifiedAt != null,
                        CreatedAt = EgyptTime.Format(user.CreatedAt)
                    });
                }

                vm.Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total };
                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, vm);
            }
        }

        public async Task<(bool Success, string Message, GetUserVM? Data)> GetById(string id)
        {
            try
            {
                var (ok, message, user) = _users.GetById(id);
                if (!ok || user == null) return (false, message, null);

                var roles = (await _userManager.GetRolesAsync(user)).ToList();
                var (hasVerification, _, latest) = _verifications.GetLatestByUser(user.Id);
                var vm = new GetUserVM
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    DisplayName = user.DisplayName,
                    Email = user.Email ?? "",
                    PhoneNumber = string.IsNullOrWhiteSpace(user.PhoneNumber) ? "-" : user.PhoneNumber,
                    Gender = user.Gender?.ToString() ?? "-",
                    Status = user.IsActive ? "Active" : "Inactive",
                    IsActive = user.IsActive,
                    IsVerified = user.IdentityVerifiedAt != null,
                    VerifiedAt = EgyptTime.Format(user.IdentityVerifiedAt),
                    CreatedAt = EgyptTime.Format(user.CreatedAt),
                    Roles = roles,
                    AvailableRoles = AllRoles.Where(r => !roles.Contains(r)).ToList()
                };

                if (hasVerification && latest != null)
                {
                    vm.LatestVerificationId = latest.Id;
                    vm.LatestVerificationStatus = latest.Status.ToString();
                }

                // NEW: load every identity request so the admin can open the ID images any time
                var (docsOk, _, docs) = _verifications.GetAllByUser(user.Id);
                if (docsOk)
                {
                    vm.Documents = docs.Select(d => new UserVerificationDocVM
                    {
                        Id = d.Id,
                        DocumentType = d.DocumentType.ToString(),
                        Status = d.Status.ToString(),
                        HasBackImage = !string.IsNullOrEmpty(d.BackImageKey),
                        SubmittedAt = EgyptTime.Format(d.SubmittedAt),
                        ReviewedAt = EgyptTime.Format(d.ReviewedAt),
                        RejectionReason = d.RejectionReason
                    }).ToList();
                }

                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, null);
            }
        }

        public async Task<(bool Success, string Message)> SetActive(string id, bool isActive, string adminId)
        {
            try
            {
                var (ok, message, user) = _users.GetById(id);
                if (!ok || user == null) return (false, message);
                if (user.IsActive == isActive) return (false, isActive ? "The account is already active." : "The account is already inactive.");
                if (!isActive)
                {
                    if (id == adminId) return (false, "You cannot deactivate your own account.");
                    if (await _userManager.IsInRoleAsync(user, Roles.Admin))
                    {
                        var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
                        if (!admins.Any(a => a.Id != id && a.IsActive)) return (false, "At least one active admin is required.");
                    }
                }

                user.IsActive = isActive;
                user.ModifiedAt = DateTime.UtcNow;
                user.ModifiedBy = adminId;
                var result = _users.Update(user);
                if (!result.Success) return (false, result.Message);
                _audit.Log(adminId, isActive ? "ActivateUser" : "DeactivateUser", "ApplicationUser", id, user.Email);
                return (true, isActive ? "Account activated." : "Account deactivated.");
            }
            catch (Exception ex) { return (false, "Unexpected error: " + ex.Message); }
        }

        public async Task<(bool Success, string Message)> AddRole(string id, string role, string adminId)
        {
            try
            {
                if (!AllRoles.Contains(role)) return (false, "Unknown role.");
                var user = await _userManager.FindByIdAsync(id);
                if (user == null) return (false, "User not found.");
                if (await _userManager.IsInRoleAsync(user, role)) return (false, "The user already has this role.");
                var result = await _userManager.AddToRoleAsync(user, role);
                if (!result.Succeeded) return (false, string.Join(" ", result.Errors.Select(e => e.Description)));
                _audit.Log(adminId, "AddRole", "ApplicationUser", id, user.Email + ": " + role);
                return (true, "Role " + role + " added.");
            }
            catch (Exception ex) { return (false, "Unexpected error: " + ex.Message); }
        }

        public async Task<(bool Success, string Message)> RemoveRole(string id, string role, string adminId)
        {
            try
            {
                if (!AllRoles.Contains(role)) return (false, "Unknown role.");
                var user = await _userManager.FindByIdAsync(id);
                if (user == null) return (false, "User not found.");
                if (!await _userManager.IsInRoleAsync(user, role)) return (false, "The user does not have this role.");
                if (role == Roles.Admin)
                {
                    if (id == adminId) return (false, "You cannot remove your own Admin role.");
                    var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
                    if (admins.Count <= 1) return (false, "At least one admin is required.");
                }

                var result = await _userManager.RemoveFromRoleAsync(user, role);
                if (!result.Succeeded) return (false, string.Join(" ", result.Errors.Select(e => e.Description)));
                _audit.Log(adminId, "RemoveRole", "ApplicationUser", id, user.Email + ": " + role);
                return (true, "Role " + role + " removed.");
            }
            catch (Exception ex) { return (false, "Unexpected error: " + ex.Message); }
        }
    }
}