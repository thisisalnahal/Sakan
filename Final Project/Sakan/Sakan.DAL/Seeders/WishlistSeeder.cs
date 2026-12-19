using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Listing;

namespace Sakan.DAL.Seeders
{
    // Gives every demo guest a default wishlist with a couple of saved places, so the wishlist
    // page has something real in it on a fresh database. Safe to run many times.
    internal static class WishlistSeeder
    {
        public static void Run(ApplicationDbContext db)
        {
            if (db.Wishlists.Any() || db.Favorites.Any())
                return;

            var guests = db.Users
                .Where(u => u.Email != null && u.Email.StartsWith("guest"))
                .OrderBy(u => u.Email)
                .ToList();

            var listings = db.Listings
                .Where(l => l.Status == ListingStatus.Published)
                .OrderBy(l => l.Id)
                .ToList();

            if (!guests.Any() || listings.Count < 2)
                return;

            var now = DateTime.UtcNow;

            for (int g = 0; g < guests.Count; g++)
            {
                var wishlist = new Wishlist
                {
                    UserId = guests[g].Id,
                    Name = "My wishlist",
                    IsDefault = true,
                    CreatedAt = now.AddDays(-20 + g)
                };

                db.Wishlists.Add(wishlist);

                // Two different places each, offset so the demo guests do not all save the same pair.
                var picks = new List<Listing>
                {
                    listings[(g * 2) % listings.Count],
                    listings[(g * 2 + 3) % listings.Count]
                }.Distinct().ToList();

                for (int p = 0; p < picks.Count; p++)
                {
                    db.Favorites.Add(new Favorite
                    {
                        UserId = guests[g].Id,
                        Wishlist = wishlist,
                        ListingId = picks[p].Id,
                        CreatedAt = now.AddDays(-15 + g).AddMinutes(p)
                    });
                }
            }

            db.SaveChanges();
        }
    }
}
