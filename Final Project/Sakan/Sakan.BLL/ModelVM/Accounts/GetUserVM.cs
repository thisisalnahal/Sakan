namespace Sakan.BLL.ModelVM.Accounts
{
    public class GetUserVM
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = "-";
        public string Gender { get; set; } = "-";
        public string Status { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsVerified { get; set; }
        public string VerifiedAt { get; set; } = "-";
        public string CreatedAt { get; set; } = "-";
        public List<string> Roles { get; set; } = new List<string>();
        public List<string> AvailableRoles { get; set; } = new List<string>();
        public int? LatestVerificationId { get; set; }
        public string? LatestVerificationStatus { get; set; }

        public List<UserVerificationDocVM> Documents { get; set; } = new List<UserVerificationDocVM>(); // NEW: all ID requests of this user
    }

    // NEW: one identity request (front/back images are loaded through AdminVerifications/Document)
    public class UserVerificationDocVM
    {
        public int Id { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool HasBackImage { get; set; }
        public string SubmittedAt { get; set; } = "-";
        public string ReviewedAt { get; set; } = "-";
        public string? RejectionReason { get; set; }
    }
}