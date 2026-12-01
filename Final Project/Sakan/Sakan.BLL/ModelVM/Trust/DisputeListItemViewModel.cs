using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.ModelVM.Trust
{
    public class DisputeListItemViewModel
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public DisputeType DisputeType { get; set; }
        public DisputeCategory Category { get; set; }
        public DisputeStatus Status { get; set; }
        public string ReportedByName { get; set; }
        public decimal? ClaimedAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewDueAt { get; set; }
    }
}