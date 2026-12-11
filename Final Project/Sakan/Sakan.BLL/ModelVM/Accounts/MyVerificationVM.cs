namespace Sakan.BLL.ModelVM.Accounts
{
    public class MyVerificationVM
    {
        public bool IsVerified { get; set; }
        public string VerifiedAt { get; set; } = "-";
        public string Gender { get; set; } = "-";

        public bool HasRequest { get; set; }
        public int RequestId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public bool IsPending { get; set; }
        public bool HasBack { get; set; }
        public string SubmittedAt { get; set; } = "-";
        public string ReviewedAt { get; set; } = "-";
        public string? RejectionReason { get; set; }

        public bool CanSubmit { get; set; }
    }
}