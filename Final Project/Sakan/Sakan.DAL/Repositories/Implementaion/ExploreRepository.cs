using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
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
            var rows = ToRows(Ordered(q).Skip(skip).Take(take));
            return (rows, total);
        }

        public List<ExploreRow> SearchTop(ExploreFilter filter, int take)
        {
            return ToRows(Ordered(Filtered(filter)).Take(take));
        }

        public List<ExploreRow> GetFeatured(int count)
        {
            
            var rows = Ordered(Filtered(new ExploreFilter()))
                .OrderByDescending(c => Db.ListingReviews.Count(r => r.Booking.ListingId == c.L.Id))
                .Take(count);

            return ToRows(rows);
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

            if (!string.IsNullOrWhiteSpace(f.Location))
            {
                var location = f.Location.Trim();
                q = q.Where(x =>
                    (x.A.City != null && x.A.City.Contains(location))
                    || (x.A.Governorate != null && x.A.Governorate.Contains(location))
                    || (x.A.District != null && x.A.District.Contains(location)));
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

        private static IOrderedQueryable<Candidate> Ordered(IQueryable<Candidate> q)
        {
            return q.OrderByDescending(x => x.L.PublishedAt).ThenBy(x => x.L.Id);
        }

        private List<ExploreRow> ToRows(IQueryable<Candidate> q)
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
                GenderPreference = x.P.GenderPreference,
                Currency = x.L.Currency
            }).ToList();

            FillPriceAndImage(rows);
            return rows;
        }

        private void FillPriceAndImage(List<ExploreRow> rows)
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

                var best = prices
                    .Where(p => p.ListingId == row.ListingId)
                    .OrderBy(p => Array.IndexOf(PeriodOrder, p.PricingPeriod))
                    .FirstOrDefault();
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