namespace Sakan.BLL.ModelVM.Accounts
{
    public class GetAllVerificationsVM
    {
        public List<VerificationRowVM> Items { get; set; } = new List<VerificationRowVM>();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public string? Status { get; set; }
    }
}
