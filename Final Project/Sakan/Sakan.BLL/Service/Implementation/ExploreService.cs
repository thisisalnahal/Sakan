
using Microsoft.Extensions.Logging;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Explore;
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
                else if (filter.CheckIn.HasValue != filter.Checkout.HasValue)
                    notice = "Choose both a check-in and a check-out date to filter by availability.";

                if (validDates)
                {
                    var fromUtc = EgyptTime.ToUtc(filter.CheckIn!.Value.Date);
                    var toUtc = EgyptTime.ToUtc(filter.Checkout!.Value.Date);
                    var available = new List<ExploreRow>();
                    var couldNotVerify = false;
                    var candidates = _repo.SearchTop(criteria, DateModeLimit);
                    foreach (var row in candidates)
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

                    // Availability is only checked for the first DateModeLimit matches. Say so
                    // instead of silently showing a shorter list and a total that is too low.
                    if (candidates.Count >= DateModeLimit)
                    {
                        var capped = $"Availability was checked for the first {DateModeLimit} matches only. Narrow the filters to see the rest.";
                        notice = notice == null ? capped : notice + " " + capped;
                    }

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
                    Items = await ToCards(rows, filter, validDates),
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Governorates = _properties.GetExploreGovernorates(),
                    CitiesByGovernorate = _properties.GetExploreCitiesByGovernorate(),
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

                vm.Cities = CitiesFor(vm.CitiesByGovernorate, filter.Governorate);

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
                return (true, string.Empty, await ToCards(rows, null, false));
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
                return (true, string.Empty, await ToCards(rows, null, false));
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

        // The city dropdown only has something to say once a governorate is chosen: the same
        // place can sit in Cairo and in Giza, so an unfiltered list of every city would offer
        // pairs that make no sense. The governorate value comes from the dropdown, but a hand
        // written URL can arrive in any case, so the lookup ignores case.
        private static List<string> CitiesFor(Dictionary<string, List<string>> map, string? governorate)
        {
            if (string.IsNullOrWhiteSpace(governorate))
                return new List<string>();

            var key = map.Keys.FirstOrDefault(k => string.Equals(k, governorate.Trim(), StringComparison.OrdinalIgnoreCase));
            return key != null ? map[key] : new List<string>();
        }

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
                MaxPrice = f.MaxPrice,
                Sort = ParseEnum<ExploreSort>(f.Sort) ?? ExploreSort.Recommended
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

        // search is the guest's Explore search, or null for the featured cards on the home page.
        // With a search, each card also carries the property/unit line and the dates, guests and
        // pricing period, which the link to the Details page passes on. Dates are only passed
        // when they were valid, i.e. when they were actually used to filter.
        private async Task<List<ListingCardVM>> ToCards(List<ExploreRow> rows, ExploreFilterVM? search, bool validDates)
        {
            var cards = new List<ListingCardVM>();
            var withMeta = search != null;
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            string? checkIn = search != null && validDates ? search.CheckIn!.Value.ToString("yyyy-MM-dd", invariant) : null;
            string? checkOut = search != null && validDates ? search.Checkout!.Value.ToString("yyyy-MM-dd", invariant) : null;
            int? guests = search != null && search.Guests > 0 ? search.Guests : (int?)null;
            string? period = search != null ? ParseEnum<PricingPeriod>(search.Period)?.ToString() : null;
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
                    // The meta line is part of the Explore card; the featured cards on the home
                    // page keep their shorter layout, so they are built without it.
                    PropertyType = withMeta ? row.PropertyType.ToString() : string.Empty,
                    UnitType = withMeta ? UnitTypeLabel(row.UnitType) : string.Empty,
                    MaxGuests = withMeta ? row.MaxGuests : 0,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    Guests = guests,
                    Period = period,
                    Rating = rating.Data ?? new RatingVM()
                });
            }

            return cards;
        }

        // "EntireProperty" is the database's word for it; the card says what a guest says.
        private static string UnitTypeLabel(UnitType unitType) => unitType switch
        {
            UnitType.EntireProperty => "Entire place",
            UnitType.PrivateRoom => "Private room",
            UnitType.HotelRoom => "Hotel room",
            _ => unitType.ToString()
        };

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
