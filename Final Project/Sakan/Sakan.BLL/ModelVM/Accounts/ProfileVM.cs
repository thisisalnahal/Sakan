namespace Sakan.BLL.ModelVM.Accounts
{
    public class ProfileVM
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = "-";
        public string Gender { get; set; } = "-";
        public bool HasPhoto { get; set; }
        public bool IsVerified { get; set; }
        public string VerifiedAt { get; set; } = "-";
        public string MemberSince { get; set; } = "-";
        public List<string> Roles { get; set; } = new List<string>();
        public RatingVM Rating { get; set; } = new RatingVM();
    }
}