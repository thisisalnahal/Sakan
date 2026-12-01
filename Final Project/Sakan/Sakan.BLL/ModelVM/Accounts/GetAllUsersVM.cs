namespace Sakan.BLL.ModelVM.Accounts
{
    public class GetAllUsersVM
    {
        public List<UserRowVM> Items { get; set; } = new List<UserRowVM>();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public string? Term { get; set; }
        public bool? IsActive { get; set; }
    }
}
