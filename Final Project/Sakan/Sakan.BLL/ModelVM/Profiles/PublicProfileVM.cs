using Sakan.BLL.ModelVM;

namespace Sakan.BLL.ModelVM.Profiles
{
    public class PublicProfileVM
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;

        // Used only to determine whether to request the image through Profile/Photo/{UserId}.
        public string? ProfileImageKey { get; set; }

        public bool IsIdentityVerified { get; set; }
        public string MemberSince { get; set; } = "-";
        public RatingVM Rating { get; set; } = new();
    }
}
