using Sakan.DAL.Enums.Listing;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class ListingListItemVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string UnitName { get; set; } = string.Empty;
        public ListingStatus Status { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}