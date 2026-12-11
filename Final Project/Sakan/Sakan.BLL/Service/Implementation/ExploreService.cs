using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Listing;

namespace Sakan.BLL.Service.Implementation
{
    internal class ExploreService : IExploreService
    {
        private readonly ApplicationDbContext _db;
        private readonly IReviewQueryService _reviews;

        public ExploreService(ApplicationDbContext db, IReviewQueryService reviews)
        {
            _db = db;
            _reviews = reviews;
        }

        public async Task<(bool Success, string Message, List<ListingCardVM> Data)> GetFeatured(int count)
        {
            if (count < 1)
                return (false, "Count must be greater than zero.", new List<ListingCardVM>());

            try
            {
                var listings = await _db.Listings
                    .AsNoTracking()
                    .Include(l => l.RentalUnit)
                        .ThenInclude(u => u.Property)
                            .ThenInclude(p => p.PropertyAddress)
                    .Include(l => l.Prices)
                    .Include(l => l.Images)
                    .Where(l => l.Status == ListingStatus.Published
                        && l.RentalUnit.IsActive
                        && l.RentalUnit.Property.IsActive)
                    .OrderByDescending(l => l.PublishedAt)
                    .ThenByDescending(l => l.CreatedAt)
                    .Take(Math.Min(count, 12))
                    .ToListAsync();

                var cards = new List<ListingCardVM>();
                foreach (var listing in listings)
                {
                    var rating = await _reviews.GetListingRating(listing.Id);
                    var address = listing.RentalUnit.Property.PropertyAddress;
                    var location = address == null
                        ? "Egypt"
                        : string.Join(", ", new[] { address.City, address.Governorate }
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Distinct());

                    cards.Add(new ListingCardVM
                    {
                        Id = listing.Id,
                        Title = listing.Title,
                        Location = location,
                        ImageUrl = $"/ListingImages/Get/{listing.Id}",
                        Price = listing.Prices.Count == 0 ? 0 : listing.Prices.Min(p => p.Price),
                        Currency = listing.Currency,
                        Rating = rating.Success && rating.Data != null ? rating.Data : new Sakan.BLL.ModelVM.RatingVM()
                    });
                }

                return (true, "", cards);
            }
            catch (Exception ex)
            {
                return (false, "Could not load featured listings: " + ex.Message, new List<ListingCardVM>());
            }
        }
    }
}
