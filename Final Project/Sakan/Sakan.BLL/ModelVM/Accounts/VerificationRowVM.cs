namespace Sakan.BLL.ModelVM.Accounts
{
    public class VerificationRowVM
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string SubmittedAt { get; set; } = string.Empty;
    }
}
