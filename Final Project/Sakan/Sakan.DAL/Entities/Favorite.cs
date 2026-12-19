namespace Sakan.DAL.Entities
{
    // One saved listing. A user can save a listing once, so (UserId, ListingId) is unique.
    public class Favorite
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public int WishlistId { get; set; }
        public int ListingId { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
        public Wishlist Wishlist { get; set; } = null!;
        public Listing Listing { get; set; } = null!;
    }
}
