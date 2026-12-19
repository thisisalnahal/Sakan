using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sakan.BLL.Helper;
using Sakan.BLL.Options;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.ModelVM.Profiles;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class ListingDetailsService : IListingDetailsService
    {
        private static readonly PricingPeriod[] PeriodOrder =
        {
            PricingPeriod.Daily,
            PricingPeriod.Weekly,
            PricingPeriod.Monthly,
            PricingPeriod.Quarterly,
            PricingPeriod.Yearly
        };

        private readonly IListingDetailsRepository _repo;
        private readonly IUserProfileService _profiles;
        private readonly IPricingService _pricing;
        private readonly IAvailabilityService _availability;
        private readonly IReviewQueryService _reviews;
        private readonly MapOptions _map;
        private readonly ILogger<ListingDetailsService> _logger;

        public ListingDetailsService(
            IListingDetailsRepository repo,
            IUserProfileService profiles,
            IPricingService pricing,
            IAvailabilityService availability,
            IReviewQueryService reviews,
            IOptions<MapOptions> map,
            ILogger<ListingDetailsService> logger)
        {
            _repo = repo;
            _profiles = profiles;
            _pricing = pricing;
            _availability = availability;
            _reviews = reviews;
            _map = map.Value;
            _logger = logger;
        }

        public async Task<(bool Success, string Message, ListingDetailsVM? Data)> GetDetails(
            int listingId, string? userId, DateTime? checkIn, DateTime? checkOut)
        {
            try
            {
                var listing = _repo.GetPublishedListing(listingId);
                if (listing == null)
                    return (false, "This listing is not available.", null);

                var unit = listing.RentalUnit;
                var property = unit.Property;
                var address = property.PropertyAddress;
                var rating = await _reviews.GetListingRating(listing.Id);
                var host = await _profiles.GetPublicProfile(property.HostId);

                // One amenity list for the guest: the property's amenities plus anything extra on the unit, without duplicates.
                var buildingAmenities = property.PropertyAmenities
                    .Select(pa => pa.Amenity)
                    .Where(a => a.IsActive)
                    .Select(ToOption)
                    .ToList();
                var unitOnlyAmenities = unit.UnitAmenities
                    .Select(ua => ua.Amenity)
                    .Where(a => a.IsActive)
                    .Select(ToOption)
                    .Where(o => buildingAmenities.All(b => b.Id != o.Id))
                    .ToList();
                var allAmenities = buildingAmenities
                    .Concat(unitOnlyAmenities)
                    .OrderBy(a => a.Category)
                    .ThenBy(a => a.Name)
                    .ToList();

                var vm = new ListingDetailsVM
                {
                    Id = listing.Id,
                    Title = listing.Title,
                    Description = listing.Description,
                    Currency = listing.Currency,
                    Area = BuildArea(address),
                    PropertyTitle = property.Title,
                    PropertyType = property.PropertyType.ToString(),
                    RentalMode = property.RentalMode.ToString(),
                    GenderLabel = GenderLabel(property.GenderPreference),
                    UnitName = unit.Name,
                    UnitType = unit.UnitType.ToString(),
                    MaxGuests = unit.MaxGuests,
                    Bedrooms = unit.Bedrooms,
                    Bathrooms = unit.Bathrooms,
                    AreaSqm = unit.AreaSqm,
                    FurnishingStatus = unit.FurnishingStatus.ToString(),
                    CheckInTime = listing.CheckInTime.ToString("HH:mm"),
                    CheckOutTime = listing.CheckOutTime.ToString("HH:mm"),
                    MinStayDays = listing.MinStayDays,
                    MaxStayDays = listing.MaxStayDays,
                    RequiresHostApproval = listing.RequiresHostApproval,
                    SecurityDepositAmount = listing.SecurityDepositAmount,
                    ImageIds = listing.Images
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.DisplayOrder)
                        .Select(i => i.Id)
                        .ToList(),
                    Prices = listing.Prices
                        .OrderBy(p => Array.IndexOf(PeriodOrder, p.PricingPeriod))
                        .Select(p =>
                        {
                            var cap = RentalPlan.AbsoluteMaxUnits(p.PricingPeriod);
                            var min = Math.Max(1, p.MinUnits ?? 1);
                            return new PriceOptionVM
                            {
                                Period = p.PricingPeriod.ToString(),
                                Amount = p.Price,
                                MinUnits = min,
                                MaxUnits = Math.Max(min, Math.Min(cap, p.MaxUnits ?? cap))
                            };
                        })
                        .ToList(),
                    BuildingAmenities = buildingAmenities,
                    UnitAmenities = unitOnlyAmenities,
                    Amenities = allAmenities,
                    SharedSpaces = property.SharedSpaces
                        .Select(s => new DetailsSpaceVM
                        {
                            Name = s.Name,
                            SpaceType = s.SpaceType.ToString(),
                            Description = s.Description
                        })
                        .ToList(),
                    PolicyName = listing.CancellationPolicy.Name,
                    PolicyDescription = listing.CancellationPolicy.Description,
                    PolicyRules = listing.CancellationPolicy.CancellationPolicyRules
                        .OrderByDescending(r => r.MinHoursBeforeCheckIn)
                        .Select(r => new PolicyRuleLineVM
                        {
                            MinHoursBeforeCheckIn = r.MinHoursBeforeCheckIn,
                            RefundPercentage = r.RefundPercentage
                        })
                        .ToList(),
                    HostId = property.HostId,
                    Host = host.Data ?? new PublicProfileVM { DisplayName = "Host" },
                    Rating = rating.Data ?? new RatingVM(),
                    Reviews = _repo.GetReviews(listing.Id, 10)
                        .Select(r => new ReviewVM
                        {
                            Rating = r.Rating,
                            Comment = r.Comment,
                            CreatedAt = r.CreatedAt,
                            ReviewerName = string.IsNullOrWhiteSpace(r.ReviewerName) ? "Guest" : r.ReviewerName
                        })
                        .ToList()
                };

                vm.Map = BuildAreaMap(address, vm.Area);

                var validDates = checkIn.HasValue && checkOut.HasValue && checkOut.Value.Date > checkIn.Value.Date;
                if (validDates)
                {
                    vm.CheckIn = checkIn!.Value.Date;
                    vm.CheckOut = checkOut!.Value.Date;
                }

                await FillResidents(vm, property.Id, unit.Id, property.RentalMode == RentalMode.SeparateRooms, vm.CheckIn, vm.CheckOut);
                await FillBookingCard(vm, listing, unit.Id, property, userId);

                var blocked = _availability.GetBlockedNights(unit.Id);
                if (blocked.Success)
                    vm.BlockedNights = blocked.Data;

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loading listing details failed.");
                return (false, UserMessages.GenericError, null);
            }
        }

        private async Task FillResidents(ListingDetailsVM vm, int propertyId, int unitId, bool isShared, DateTime? checkIn, DateTime? checkOut)
        {
            if (!isShared) return;

            var fromUtc = checkIn.HasValue ? EgyptTime.ToUtc(checkIn.Value) : DateTime.UtcNow;
            var toUtc = checkOut.HasValue ? EgyptTime.ToUtc(checkOut.Value) : DateTime.UtcNow.AddDays(1);

            foreach (var residentId in _repo.GetCurrentResidentIds(propertyId, unitId, fromUtc, toUtc))
            {
                var profile = await _profiles.GetPublicProfile(residentId);
                if (!profile.Success || profile.Data == null) continue;

                
                vm.Residents.Add(new ResidentVM
                {
                    UserId = residentId,
                    DisplayName = profile.Data.DisplayName,
                    IsIdentityVerified = profile.Data.IsIdentityVerified,
                    Rating = profile.Data.Rating
                });
            }
        }

        private async Task FillBookingCard(ListingDetailsVM vm, Listing listing, int unitId, Property property, string? userId)
        {
            vm.IsAuthenticated = !string.IsNullOrEmpty(userId);
            vm.IsOwner = vm.IsAuthenticated && property.HostId == userId;

            if (vm.IsAuthenticated && !vm.IsOwner)
            {
                var eligibility = await _profiles.GetEligibility(userId!);
                if (eligibility.Success && eligibility.Data != null)
                {
                    if (!eligibility.Data.CanBook)
                        vm.BlockedReason = "Your account cannot make bookings right now.";
                    else if (property.GenderPreference.HasValue && !eligibility.Data.IsIdentityVerified)
                        vm.BlockedReason = "This listing needs a verified identity. Verify your identity from your profile.";
                    else if (property.GenderPreference.HasValue
                        && eligibility.Data.Gender != (property.GenderPreference.Value == GenderPreference.MaleOnly ? Gender.Male : Gender.Female))
                        vm.BlockedReason = property.GenderPreference.Value == GenderPreference.MaleOnly
                            ? "This listing is available to men only."
                            : "This listing is available to women only.";
                }
            }

            if (!vm.CheckIn.HasValue || !vm.CheckOut.HasValue) return;

            var nights = (vm.CheckOut.Value - vm.CheckIn.Value).Days;
            if (vm.CheckIn.Value < DateTime.UtcNow.ToCairo().Date)
            {
                vm.QuoteMessage = "Check-in cannot be in the past.";
                return;
            }

            if (listing.MinStayDays.HasValue && nights < listing.MinStayDays.Value)
            {
                vm.QuoteMessage = $"The minimum stay is {listing.MinStayDays.Value} night(s).";
                return;
            }

            if (listing.MaxStayDays.HasValue && nights > listing.MaxStayDays.Value)
            {
                vm.QuoteMessage = $"The maximum stay is {listing.MaxStayDays.Value} night(s).";
                return;
            }

            var inUtc = EgyptTime.ToUtc(vm.CheckIn.Value + listing.CheckInTime.ToTimeSpan());
            var outUtc = EgyptTime.ToUtc(vm.CheckOut.Value + listing.CheckOutTime.ToTimeSpan());
            if (inUtc <= DateTime.UtcNow)
            {
                vm.QuoteMessage = "The listing's check-in time has already passed for this date.";
                return;
            }

            var availability = await _availability.IsAvailable(unitId, inUtc, outUtc);
            vm.IsAvailable = availability.Success ? availability.Data : (bool?)null;

            if (vm.IsAvailable == false)
            {
                vm.QuoteMessage = "These dates are not available. Try other dates.";
                return;
            }

            var quote = await _pricing.Quote(listing.Id, vm.CheckIn.Value, vm.CheckOut.Value);
            if (quote.Success && quote.Data != null)
                vm.Quote = quote.Data;
            else
                vm.QuoteMessage = quote.Message;

            vm.CanBookNow = vm.IsAuthenticated
                && !vm.IsOwner
                && vm.BlockedReason == null
                && vm.Quote != null
                && vm.IsAvailable != false;
        }

        // Before a booking is confirmed the guest sees the neighbourhood, not the door: the point
        // is rounded onto a coarse grid (Map:AreaPrecision, 2 decimals is about 1 km) and shown
        // wide (Map:AreaZoom), so neither the page nor the frame URL carries the exact address.
        private MapFrameVM? BuildAreaMap(PropertyAddress? address, string area)
        {
            if (address == null)
                return null;

            var latitude = MapEmbed.Soften((double)address.Latitude, _map.AreaPrecision);
            var longitude = MapEmbed.Soften((double)address.Longitude, _map.AreaPrecision);
            var hasPoint = MapEmbed.HasCoordinates((decimal)latitude, (decimal)longitude);

            return new MapFrameVM
            {
                Src = MapEmbed.EmbedSrc(latitude, longitude, _map.AreaZoom, _map),
                Latitude = hasPoint ? latitude : null,
                Longitude = hasPoint ? longitude : null,
                Zoom = _map.AreaZoom,
                IsApproximate = true,
                AreaRadiusMeters = MapEmbed.AreaRadiusMeters(_map.AreaPrecision),
                Title = string.IsNullOrWhiteSpace(area)
                    ? "Map of the area around this place"
                    : "Map of the area around " + area,
                AreaText = area,
                LinkUrl = string.IsNullOrWhiteSpace(area) ? null : MapEmbed.OpenUrl(area),
                Caption = "The exact address is shared after your booking is confirmed."
            };
        }

        private static string BuildArea(PropertyAddress? a)
        {
            if (a == null) return string.Empty;
            return string.Join(", ", new[] { a.District, a.City, a.Governorate }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct());
        }

        private static string? GenderLabel(GenderPreference? g)
        {
            return g switch
            {
                GenderPreference.FemaleOnly => "Women only",
                GenderPreference.MaleOnly => "Men only",
                _ => null
            };
        }

        private static AmenityOptionVM ToOption(Amenity a)
        {
            return new AmenityOptionVM
            {
                Id = a.Id,
                Name = a.Name,
                Category = a.Category,
                Icon = a.Icon
            };
        }
    }
}
