using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class ListingReviewRepository : IListingReviewRepository
    {
        private readonly ApplicationDbContext Db;

        public ListingReviewRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public (bool, string?) Create(ListingReview listingReview)
        {
            try
            {
                Db.ListingReviews.Add(listingReview);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?) Edit(ListingReview newListingReview, int oldListingReviewId)
        {
            try
            {
                var oldListingReview = Db.ListingReviews.FirstOrDefault(a => a.Id == oldListingReviewId);
                if (oldListingReview == null)
                    return (true, "There is no Data :(");

                oldListingReview.BookingId = newListingReview.BookingId;
                oldListingReview.Rating = newListingReview.Rating;
                oldListingReview.Comment = newListingReview.Comment;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?, List<ListingReview>?) GetAll()
        {
            try
            {
                var result = Db.ListingReviews.ToList();
                if (result.Count > 0)
                    return (false, null, result);
                return (true, "There is no Data :(", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        public (bool, string?, ListingReview?) GetById(int ListingReviewId)
        {
            try
            {
                var result = Db.ListingReviews.FirstOrDefault(a => a.Id == ListingReviewId);
                if (result != null)
                    return (false, null, result);
                return (true, "There is no Data :(", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        public (bool, string?) Delete(int ListingReviewId)
        {
            try
            {
                var result = Db.ListingReviews.FirstOrDefault(a => a.Id == ListingReviewId);
                if (result == null)
                    return (true, "There is no Data :(");

                Db.ListingReviews.Remove(result);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?, List<ListingReview>?, int) GetPaged(int? rating, DateTime? fromUtc, DateTime? toUtcExclusive, int page, int pageSize)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;

                IQueryable<ListingReview> query = Db.ListingReviews
                    .AsNoTracking()
                    .Include(r => r.Booking).ThenInclude(b => b.Listing);

                if (rating.HasValue)
                    query = query.Where(r => r.Rating == rating.Value);
                if (fromUtc.HasValue)
                    query = query.Where(r => r.CreatedAt >= fromUtc.Value);
                if (toUtcExclusive.HasValue)
                    query = query.Where(r => r.CreatedAt < toUtcExclusive.Value);

                var total = query.Count();
                var items = query
                    .OrderByDescending(r => r.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return (false, null, items, total);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null, 0);
            }
        }
    }
}
