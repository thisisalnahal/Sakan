using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class FavoriteService : IFavoriteService
    {
        private readonly IFavoriteRepository _repo;
        private readonly IReviewQueryService _reviews;

        public FavoriteService(IFavoriteRepository repo, IReviewQueryService reviews)
        {
            _repo = repo;
            _reviews = reviews;
        }

        public (bool Success, string Message, HashSet<int>? Data) GetFavoriteIds(string userId)
        {
            try
            {
                var result = _repo.GetListingIds(userId);
                if (!result.Success)
                    return (false, result.Message, null);

                return (true, string.Empty, new HashSet<int>(result.Data));
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, bool Data) Toggle(string userId, int listingId)
        {
            if (listingId <= 0)
                return (false, "Listing not found.", false);

            return _repo.Toggle(userId, listingId);
        }

        public async Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetWishlist(string userId)
        {
            try
            {
                var result = _repo.GetForUser(userId);
                if (!result.Success)
                    return (false, result.Message, null);

                var cards = new List<ListingCardVM>();
                foreach (var favorite in result.Data)
                {
                    var listing = favorite.Listing;
                    if (listing == null)
                        continue;

                    var rating = await _reviews.GetListingRating(listing.Id);

                    cards.Add(new ListingCardVM
                    {
                        Id = listing.Id,
                        Title = listing.Title,
                        Location = BuildLocation(listing),
                        ImageUrl = PrimaryImageUrl(listing),
                        Price = DailyPrice(listing, out var period),
                        PriceUnit = UnitLabel(period),
                        Currency = listing.Currency,
                        Rating = rating.Data ?? new RatingVM()
                    });
                }

                return (true, string.Empty, cards);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        // Area only (district, city, governorate), never the street or building.
        private static string BuildLocation(Listing listing)
        {
            var address = listing.RentalUnit?.Property?.PropertyAddress;
            if (address == null)
                return string.Empty;

            var area = new[] { address.District, address.City, address.Governorate }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct();

            return string.Join(", ", area);
        }

        private static string PrimaryImageUrl(Listing listing)
        {
            var image = listing.Images?
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .FirstOrDefault();

            return image == null ? string.Empty : $"/ListingImages/Get/{image.Id}";
        }

        // The cheapest period wins, the same order the explore query uses, so a card says
        // "/ night" only when the number really is a nightly price.
        private static decimal DailyPrice(Listing listing, out PricingPeriod? period)
        {
            period = null;
            if (listing.Prices == null || listing.Prices.Count == 0)
                return 0m;

            var order = new[]
            {
                PricingPeriod.Daily, PricingPeriod.Weekly, PricingPeriod.Monthly,
                PricingPeriod.Quarterly, PricingPeriod.Yearly
            };

            var best = listing.Prices
                .Where(p => order.Contains(p.PricingPeriod))
                .OrderBy(p => Array.IndexOf(order, p.PricingPeriod))
                .FirstOrDefault();

            if (best == null)
                return 0m;

            period = best.PricingPeriod;
            return best.Price;
        }

        private static string UnitLabel(PricingPeriod? period) => period switch
        {
            PricingPeriod.Daily => "/ night",
            PricingPeriod.Weekly => "/ week",
            PricingPeriod.Monthly => "/ month",
            PricingPeriod.Quarterly => "/ quarter",
            PricingPeriod.Yearly => "/ year",
            _ => string.Empty
        };
    }
}
