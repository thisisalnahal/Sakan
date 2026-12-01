namespace Sakan.BLL.ModelVM.Trust
{
    public class ReviewListItemViewModel
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }        
        public string? ReviewerName { get; set; }    
        public string? RevieweeName { get; set; }        
        public string? ListingTitle { get; set; }       
    }
}
