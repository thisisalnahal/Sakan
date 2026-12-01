namespace Sakan.BLL.ModelVM.Accounts
{
    public class DashboardVM
    {
        public List<StatItem> Cards { get; set; } = new List<StatItem>();
        public List<AuditRowVM> RecentActivity { get; set; } = new List<AuditRowVM>();
    }
}
