namespace Sakan.BLL.ModelVM.Profiles
{
    public class PublicProfileVM
    {
        public string DisplayName { get; set; } = string.Empty;
        public string? ProfileImageKey { get; set; }
        public bool IsIdentityVerified { get; set; }
        public RatingVM Rating { get; set; } = new();
    }
}
