namespace Sakan.BLL.ModelVM.Accounts
{
    public class AuditRowVM
    {
        public int Id { get; set; }
        public string At { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Details { get; set; } = "-";
    }
}
