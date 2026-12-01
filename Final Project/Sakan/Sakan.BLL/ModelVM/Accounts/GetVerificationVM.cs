namespace Sakan.BLL.ModelVM.Accounts
{
    public class GetVerificationVM
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Gender { get; set; } = "-";
        public string DocumentType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsPending { get; set; }
        public bool HasBackImage { get; set; }
        public string SubmittedAt { get; set; } = string.Empty;
        public string ReviewedAt { get; set; } = "-";
        public string? RejectionReason { get; set; }
    }
}
