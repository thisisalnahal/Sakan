using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Explore;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Repositories.Abstraction;
using PropApproval = Sakan.DAL.Enums.Property.PropertyApprovalStatus; // NEW

namespace Sakan.DAL.Repositories.Implementaion
{
    public class ExploreRepository : IExploreRepository
    {
        private static readonly PricingPeriod[] PeriodOrder =
        {
            PricingPeriod.Daily, PricingPeriod.Weekly, PricingPeriod.Monthly,
            PricingPeriod.Quarterly, PricingPeriod.Yearly
        };

        private readonly ApplicationDbContext Db;

        public ExploreRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        private sealed class Candidate
        {
            public Listing L { get; set; } = null!;
            public RentalUnit U { get; set; } = null!;
            public Property P { get; set; } = null!;
            public PropertyAddress A { get; set; } = null!;
        }

        public (List<ExploreRow> Rows, int TotalCount) Search(ExploreFilter filter, int skip, int take)
        {
            var q = Filtered(filter);
            var total = q.Count();
            var rows = ToRows(Ordered(q, filter.Sort, filter.Period).Skip(skip).Take(take), filter.Period);
            return (rows, total);
        }

        public List<ExploreRow> SearchTop(ExploreFilter filter, int take)
        {
            return ToRows(Ordered(Filtered(filter), filter.Sort, filter.Period).Take(take), filter.Period);
        }

        public List<ExploreRow> GetFeatured(int count)
        {
            
            var rows = Ordered(Filtered(new ExploreFilter()), ExploreSort.Recommended, null)
                .OrderByDescending(c => Db.ListingReviews.Count(r => r.Booking.ListingId == c.L.Id))
                .Take(count);

            return ToRows(rows, null);
        }

        public ImageAccessRow? GetImageAccess(int imageId)
        {
            return (from i in Db.ListingImages.AsNoTracking()
                    join l in Db.Listings on i.ListingId equals l.Id
                    join u in Db.RentalUnits on l.RentalUnitId equals u.Id
                    join p in Db.Properties on u.PropertyId equals p.Id
                    where i.Id == imageId
                    select new ImageAccessRow
                    {
                        StorageKey = i.StorageKey,
                        IsPublished = l.Status == ListingStatus.Published && p.ApprovalStatus == PropApproval.Approved, // MODIFIED
                        HostId = p.HostId
                    }).FirstOrDefault();
        }


        private IQueryable<Candidate> Filtered(ExploreFilter f)
        {
            var q =
                from l in Db.Listings.AsNoTracking()
                join u in Db.RentalUnits on l.RentalUnitId equals u.Id
                join p in Db.Properties on u.PropertyId equals p.Id
                join a in Db.Set<PropertyAddress>() on p.Id equals a.PropertyId
                where l.Status == ListingStatus.Published && u.IsActive && p.IsActive
                      && p.ApprovalStatus == PropApproval.Approved   // NEW: only admin-approved properties
                select new Candidate { L = l, U = u, P = p, A = a };

            // City and governorate are free text on both sides: the host types them when
            // creating the property and the guest types them when searching. Equality only
            // matched a character-for-character copy, so both filters now trim and fold case
            // before looking for the term inside the stored value.
            if (!string.IsNullOrWhiteSpace(f.Governorate))
            {
                var governorate = f.Governorate.Trim().ToLower();
                q = q.Where(x => x.A.Governorate != null && x.A.Governorate.ToLower().Contains(governorate));
            }

            if (!string.IsNullOrWhiteSpace(f.City))
            {
                var city = f.City.Trim().ToLower();
                q = q.Where(x => x.A.City != null && x.A.City.ToLower().Contains(city));
            }

            // The keyword box searches the listing title and the area the guest would name:
            // district and city. The governorate has its own dropdown, so it is not searched
            // here as well, and the term is folded to lower case like the two filters above.
            if (!string.IsNullOrWhiteSpace(f.Location))
            {
                var location = f.Location.Trim().ToLower();
                q = q.Where(x =>
                    x.L.Title.ToLower().Contains(location)
                    || (x.A.District != null && x.A.District.ToLower().Contains(location))
                    || (x.A.City != null && x.A.City.ToLower().Contains(location)));
            }

            if (f.PropertyType.HasValue)
                q = q.Where(x => x.P.PropertyType == f.PropertyType.Value);

            if (f.UnitType.HasValue)
                q = q.Where(x => x.U.UnitType == f.UnitType.Value);

            if (f.Guests.HasValue)
                q = q.Where(x => x.U.MaxGuests >= f.Guests.Value);

            if (f.Gender.HasValue)
                q = q.Where(x => x.P.GenderPreference == f.Gender.Value);


            foreach (var amenityId in f.AmenityIds.Distinct())
            {
                var id = amenityId;
                q = q.Where(x =>
                    Db.PropertyAmenities.Any(pa => pa.PropertyId == x.P.Id && pa.AmenityId == id)
                    || Db.UnitAmenities.Any(ua => ua.RentalUnitId == x.U.Id && ua.AmenityId == id));
            }


            // A price range used to be ignored unless a period was chosen. ListingPrice.Price
            // is the amount for one unit of that row's own PricingPeriod and nothing in the app
            // converts between periods, so a range without a period is applied to the Daily row,
            // which is the price the card already shows as "from" (FillPriceAndImage orders
            // Daily first and PriceUnitFor maps Daily to "/ night").
            if (f.MinPrice.HasValue || f.MaxPrice.HasValue)
            {
                var period = f.Period ?? PricingPeriod.Daily;
                var min = f.MinPrice;
                var max = f.MaxPrice;

                q = q.Where(x => Db.ListingPrices.Any(lp =>
                    lp.ListingId == x.L.Id
                    && lp.PricingPeriod == period
                    && (min == null || lp.Price >= min)
                    && (max == null || lp.Price <= max)));
            }

            return q;
        }

        // A rating is pulled toward a prior of 4.0 worth 5 reviews, so one 5-star review does
        // not outrank 4.8 from two hundred guests.
        private const double RatingPriorMean = 4.0;
        private const double RatingPriorWeight = 5.0;

        // Recommended keeps the newest published listing first.
        //
        // The price orders compare the price of ONE period: the one picked in the filter, Daily
        // when none is picked (which is also the price the card shows first). A nightly and a
        // monthly price cannot be compared, so a listing with no price in that period comes
        // last in both directions. Ordering on "has a price" first also avoids a sentinel such
        // as decimal.MaxValue inside the SQL.
        //
        // Rating: listings with no review yet come last, the rest by the weighted average above.
        private IOrderedQueryable<Candidate> Ordered(IQueryable<Candidate> q, ExploreSort sort, PricingPeriod? preferred)
        {
            var period = preferred ?? PricingPeriod.Daily;

            switch (sort)
            {
                case ExploreSort.PriceLowToHigh:
                    return q
                        .OrderBy(x => Db.ListingPrices.Any(lp => lp.ListingId == x.L.Id && lp.PricingPeriod == period) ? 0 : 1)
                        .ThenBy(x => Db.ListingPrices
                            .Where(lp => lp.ListingId == x.L.Id && lp.PricingPeriod == period)
                            .Min(lp => (decimal?)lp.Price))
                        .ThenBy(x => x.L.Id);

                case ExploreSort.PriceHighToLow:
                    return q
                        .OrderBy(x => Db.ListingPrices.Any(lp => lp.ListingId == x.L.Id && lp.PricingPeriod == period) ? 0 : 1)
                        .ThenByDescending(x => Db.ListingPrices
                            .Where(lp => lp.ListingId == x.L.Id && lp.PricingPeriod == period)
                            .Max(lp => (decimal?)lp.Price))
                        .ThenBy(x => x.L.Id);

                case ExploreSort.Rating:
                    return q
                        .OrderByDescending(x => Db.ListingReviews.Any(r => r.Booking.ListingId == x.L.Id))
                        .ThenByDescending(x =>
                            ((Db.ListingReviews
                                .Where(r => r.Booking.ListingId == x.L.Id)
                                .Sum(r => (double?)r.Rating) ?? 0d) + RatingPriorMean * RatingPriorWeight)
                            / (Db.ListingReviews.Count(r => r.Booking.ListingId == x.L.Id) + RatingPriorWeight))
                        .ThenByDescending(x => x.L.PublishedAt)
                        .ThenBy(x => x.L.Id);

                default:
                    return q.OrderByDescending(x => x.L.PublishedAt).ThenBy(x => x.L.Id);
            }
        }

        // preferred is the pricing period the guest filtered by. The card shows that period's
        // price when the listing has one, otherwise the first priced period (Daily first).
        private List<ExploreRow> ToRows(IQueryable<Candidate> q, PricingPeriod? preferred)
        {
            var rows = q.Select(x => new ExploreRow
            {
                ListingId = x.L.Id,
                RentalUnitId = x.U.Id,
                Title = x.L.Title,
                City = x.A.City,
                Governorate = x.A.Governorate,
                District = x.A.District,
                PropertyType = x.P.PropertyType,
                UnitType = x.U.UnitType,
                MaxGuests = x.U.MaxGuests,
                GenderPreference = x.P.GenderPreference,
                Currency = x.L.Currency
            }).ToList();

            FillPriceAndImage(rows, preferred);
            return rows;
        }

        private void FillPriceAndImage(List<ExploreRow> rows, PricingPeriod? preferred)
        {
            if (rows.Count == 0) return;

            var ids = rows.Select(r => r.ListingId).ToList();

            var prices = Db.ListingPrices.AsNoTracking()
                .Where(p => ids.Contains(p.ListingId))
                .Select(p => new { p.ListingId, p.PricingPeriod, p.Price })
                .ToList();

            var images = Db.ListingImages.AsNoTracking()
                .Where(i => ids.Contains(i.ListingId))
                .Select(i => new { i.Id, i.ListingId, i.IsPrimary, i.DisplayOrder })
                .ToList();

            foreach (var row in rows)
            {

                var forListing = prices.Where(p => p.ListingId == row.ListingId).ToList();

                var best = forListing
                    .OrderBy(p => Array.IndexOf(PeriodOrder, p.PricingPeriod))
                    .FirstOrDefault();

                if (preferred.HasValue)
                {
                    var wanted = forListing.FirstOrDefault(p => p.PricingPeriod == preferred.Value);
                    if (wanted != null) best = wanted;
                }

                row.FromPrice = best?.Price;
                row.FromPeriod = best?.PricingPeriod;

                var image = images
                    .Where(i => i.ListingId == row.ListingId)
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.DisplayOrder)
                    .FirstOrDefault();
                row.PrimaryImageId = image?.Id;
            }
        }
    }
}