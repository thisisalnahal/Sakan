namespace Sakan.BLL.ModelVM.Accounts
{
    public class GetAllAuditLogVM
    {
        public List<AuditRowVM> Items { get; set; } = new List<AuditRowVM>();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public List<AuditActorVM> Actors { get; set; } = new List<AuditActorVM>();
        public string? ActorId { get; set; }
        public string? EntityType { get; set; }
        public string? FromDate { get; set; }
        public string? ToDate { get; set; }
    }
}
