using Sakan.DAL.Enums.AvailabilityBlock;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class BlockListItemVM
    {
        public int Id { get; set; }
        public int RentalUnitId { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public BlockType BlockType { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}