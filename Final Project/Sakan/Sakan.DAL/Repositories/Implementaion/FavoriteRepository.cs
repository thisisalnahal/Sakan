using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class FavoriteRepository : IFavoriteRepository
    {
        private readonly ApplicationDbContext _db;

        public FavoriteRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (bool Success, string Message, List<int> Data) GetListingIds(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return (true, "", new List<int>());

                var ids = _db.Set<Favorite>()
                    .AsNoTracking()
                    .Where(f => f.UserId == userId)
                    .Select(f => f.ListingId)
                    .ToList();

                return (true, "", ids);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<int>());
            }
        }

        public (bool Success, string Message, bool Data) Toggle(string userId, int listingId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return (false, "Sign in to save a place.", false);

                if (!_db.Set<Listing>().Any(l => l.Id == listingId))
                    return (false, "Listing not found.", false);

                var existing = _db.Set<Favorite>()
                    .FirstOrDefault(f => f.UserId == userId && f.ListingId == listingId);

                if (existing != null)
                {
                    _db.Set<Favorite>().Remove(existing);
                    _db.SaveChanges();
                    _db.ChangeTracker.Clear();
                    return (true, "Removed from your wishlist.", false);
                }

                var wishlist = _db.Set<Wishlist>()
                    .FirstOrDefault(w => w.UserId == userId && w.IsDefault);

                if (wishlist == null)
                {
                    wishlist = new Wishlist
                    {
                        UserId = userId,
                        Name = "My wishlist",
                        IsDefault = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.Set<Wishlist>().Add(wishlist);
                    _db.SaveChanges();
                }

                _db.Set<Favorite>().Add(new Favorite
                {
                    UserId = userId,
                    WishlistId = wishlist.Id,
                    ListingId = listingId,
                    CreatedAt = DateTime.UtcNow
                });
                _db.SaveChanges();
                _db.ChangeTracker.Clear();

                return (true, "Saved to your wishlist.", true);
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message, false);
            }
        }

        public (bool Success, string Message, List<Favorite> Data) GetForUser(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return (true, "", new List<Favorite>());

                var favorites = _db.Set<Favorite>()
                    .AsNoTracking()
                    .Include(f => f.Listing)
                        .ThenInclude(l => l.Images)
                    .Include(f => f.Listing)
                        .ThenInclude(l => l.Prices)
                    .Include(f => f.Listing)
                        .ThenInclude(l => l.RentalUnit)
                            .ThenInclude(u => u.Property)
                                .ThenInclude(p => p.PropertyAddress)
                    .Where(f => f.UserId == userId)
                    .OrderByDescending(f => f.CreatedAt)
                    .ThenBy(f => f.Id)
                    .ToList();

                return (true, "", favorites);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<Favorite>());
            }
        }
    }
}
