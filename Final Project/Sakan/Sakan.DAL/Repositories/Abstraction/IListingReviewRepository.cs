using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IListingReviewRepository
    {
        (bool, string?) Create(ListingReview listingReview);
        (bool, string?) Edit(ListingReview newListingReview, int oldListingReviewId);
        (bool, string?, List<ListingReview>?) GetAll();
        (bool, string?, ListingReview?) GetById(int ListingReviewId);
        (bool, string?) Delete(int ListingReviewId);

        // NEW: one page of listing reviews (filters are optional). toUtcExclusive: CreatedAt must be BEFORE it.
        // Empty result is not an error. Last value = total count before paging.
        (bool, string?, List<ListingReview>?, int) GetPaged(int? rating, DateTime? fromUtc, DateTime? toUtcExclusive, int page, int pageSize);
    }
}
