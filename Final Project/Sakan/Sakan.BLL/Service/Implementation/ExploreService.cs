
using Microsoft.Extensions.Logging;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.RentalUnit;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class ExploreService : IExploreService
    {
        private const int PageSize = 12;
        private const int DateModeLimit = 200;
        private readonly IExploreRepository _repo;
        private readonly IPropertyRepository _properties;
        private readonly IAmenityRepository _amenities;
        private readonly IAvailabilityService _availability;
        private readonly IReviewQueryService _reviews;
        private readonly ILogger<ExploreService> _logger;

        public ExploreService(
            IExploreRepository repo,
            IPropertyRepository properties,
            IAmenityRepository amenities,
            IAvailabilityService availability,
            IReviewQueryService reviews,
            ILogger<ExploreService> logger)
        {
            _repo = repo;
            _properties = properties;
            _amenities = amenities;
            _availability = availability;
            _reviews = reviews;
            _logger = logger;
        }

        public async Task<(bool Success, string Message, ExploreVM? Data)> Search(ExploreFilterVM filter)
        {
            try
            {
                var page = filter.Page < 1 ? 1 : filter.Page;
                filter.Page = page;
                var criteria = ToCriteria(filter);
                string? notice = null;
                List<ExploreRow> rows;
                int total;
                var bothDates = filter.CheckIn.HasValue && filter.Checkout.HasValue;
                var validDates = bothDates
                    && filter.Checkout!.Value.Date > filter.CheckIn!.Value.Date
                    && filter.CheckIn.Value.Date >= EgyptTime.ToCairo(DateTime.UtcNow).Date;
                if (bothDates && !validDates)
                    notice = "Choose a future check-in and a check-out after it, so the dates were ignored.";

                if (validDates)
                {
                    var fromUtc = EgyptTime.ToUtc(filter.CheckIn!.Value.Date);
                    var toUtc = EgyptTime.ToUtc(filter.Checkout!.Value.Date);
                    var available = new List<ExploreRow>();
                    var couldNotVerify = false;
                    foreach (var row in _repo.SearchTop(criteria, DateModeLimit))
                    {
                        var check = await _availability.IsAvailable(row.RentalUnitId, fromUtc, toUtc);
                        if (!check.Success)
                        {
                            couldNotVerify = true;
                        }
                        else if (check.Data)
                        {
                            available.Add(row);
                        }
                    }

                    if (couldNotVerify)
                        notice = "Availability could not be verified for every result, so only confirmed matches are shown.";

                    total = available.Count;
                    rows = available.Skip((page - 1) * PageSize).Take(PageSize).ToList();
                }
                else
                {
                    (rows, total) = _repo.Search(criteria, (page - 1) * PageSize, PageSize);
                }

                var vm = new ExploreVM
                {
                    Filter = filter,
                    Notice = notice,
                    Items = await ToCards(rows),
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Governorates = _properties.GetExploreGovernorates(),
                    PropertyTypes = Enum.GetNames<PropertyType>().ToList(),
                    UnitTypes = Enum.GetNames<UnitType>().ToList(),
                    Genders = Enum.GetNames<GenderPreference>().ToList(),
                    Periods = Enum.GetNames<PricingPeriod>().ToList(),
                    Amenities = _amenities.GetPaged(null, true, 1, 200).Items
                        .Select(a => new AmenityOptionVM
                        {
                            Id = a.Id,
                            Name = a.Name,
                            Category = a.Category,
                            Icon = a.Icon
                        }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Explore search failed.");
                return (false, UserMessages.GenericError, null);
            }
        }

        public async Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetFeatured(int count)
        {
            try
            {
                if (count < 1) count = 6;
                var rows = _repo.GetFeatured(count);
                return (true, string.Empty, await ToCards(rows));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loading featured listings failed.");
                return (false, UserMessages.GenericError, null);
            }
        }

        public async Task<(bool Success, string Message, List<ListingCardVM>? Data)> GetLatest(int count, IEnumerable<int> excludeListingIds)
        {
            try
            {
                if (count < 1) count = 8;
                var exclude = (excludeListingIds ?? Enumerable.Empty<int>()).ToHashSet();
                var rows = _repo.SearchTop(new ExploreFilter(), count + exclude.Count)
                    .Where(r => !exclude.Contains(r.ListingId))
                    .Take(count)
                    .ToList();
                return (true, string.Empty, await ToCards(rows));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loading latest listings failed.");
                return (false, UserMessages.GenericError, null);
            }
        }

        public List<string> GetAvailableGovernorates()
        {
            try
            {
                return _properties.GetExploreGovernorates();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loading governorates failed.");
                return new List<string>();
            }
        }

        private static string PriceUnitFor(PricingPeriod? period) => period switch
        {
            PricingPeriod.Daily => "/ night",
            PricingPeriod.Weekly => "/ week",
            PricingPeriod.Monthly => "/ month",
            PricingPeriod.Quarterly => "/ quarter",
            PricingPeriod.Yearly => "/ year",
            _ => string.Empty
        };

        private static ExploreFilter ToCriteria(ExploreFilterVM f)
        {
            return new ExploreFilter
            {
                Governorate = Clean(f.Governorate),
                City = Clean(f.City),
                Location = Clean(f.Location),
                PropertyType = ParseEnum<PropertyType>(f.PropertyType),
                UnitType = ParseEnum<UnitType>(f.UnitType),
                Guests = f.Guests > 0 ? f.Guests : (int?)null,
                AmenityIds = f.AmenityIds ?? new List<int>(),
                Gender = ParseEnum<GenderPreference>(f.Gender),
                Period = ParseEnum<PricingPeriod>(f.Period),
                MinPrice = f.MinPrice,
                MaxPrice = f.MaxPrice
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static T? ParseEnum<T>(string? value) where T : struct, Enum
        {
            if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse<T>(value, true, out var parsed) && Enum.IsDefined(parsed))
                return parsed;
            return null;
        }

        private async Task<List<ListingCardVM>> ToCards(List<ExploreRow> rows)
        {
            var cards = new List<ListingCardVM>();
            foreach (var row in rows)
            {
                var rating = await _reviews.GetListingRating(row.ListingId);
                cards.Add(new ListingCardVM
                {
                    Id = row.ListingId,
                    Title = row.Title,
                    Location = BuildLocation(row),
                    ImageUrl = row.PrimaryImageId.HasValue ? $"/ListingImages/Get/{row.PrimaryImageId.Value}" : string.Empty,
                    Price = row.FromPrice ?? 0m,
                    PriceUnit = PriceUnitFor(row.FromPeriod),
                    Currency = row.Currency,
                    Rating = rating.Data ?? new RatingVM()
                });
            }

            return cards;
        }

        // Area only (district, city, governorate) never the street, building or apartment.
        private static string BuildLocation(ExploreRow row)
        {
            var area = new[] { row.District, row.City, row.Governorate }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();
            var text = string.Join(", ", area);
            if (row.GenderPreference == GenderPreference.FemaleOnly) text += " · Women only";
            if (row.GenderPreference == GenderPreference.MaleOnly) text += " · Men only";
            return text;
        }
    }
}
