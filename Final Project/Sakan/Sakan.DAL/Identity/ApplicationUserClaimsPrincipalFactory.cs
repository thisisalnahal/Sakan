using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using System.Security.Claims;

namespace Sakan.DAL.Identity
{
    // Adds the display name to the login cookie, so the pages can show a name instead of the email.
    internal class ApplicationUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
    {
        public ApplicationUserClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            identity.AddClaim(new Claim(SakanClaims.DisplayName, user.DisplayName ?? string.Empty));
            identity.AddClaim(new Claim(SakanClaims.FullName, user.FullName ?? string.Empty));
            return identity;
        }
    }
}
