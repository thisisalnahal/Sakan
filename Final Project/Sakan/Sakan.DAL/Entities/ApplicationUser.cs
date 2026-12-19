using Microsoft.AspNetCore.Identity;
using Sakan.DAL.Enums.ApplicationUser;

namespace Sakan.DAL.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public Gender? Gender { get; set; }
        public string? ProfileImageKey { get; set; }
        public DateTime? IdentityVerifiedAt { get; set; }
        public ApplicationUser? IdentityVerifiedBy { get; set; }
        public bool IsActive { get; set; } = true;
        public string? CreatedBy { get; set; }
        public string? ModifiedBy { get; set; }
        public string? DeletedBy { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}