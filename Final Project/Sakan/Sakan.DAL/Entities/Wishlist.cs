namespace Sakan.DAL.Entities
{
    // A guest's saved places. Every user gets one default list ("My wishlist"); the heart on a
    // listing card adds or removes a Favorite in it.
    public class Wishlist
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string Name { get; set; } = null!;
        public bool IsDefault { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}
