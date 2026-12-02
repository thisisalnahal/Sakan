using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IUserReviewRepository
    {
        (bool, string?) Create(UserReview userReview);
        (bool, string?) Edit(UserReview newUserReview, int oldUserReviewId);
        (bool, string?, List<UserReview>?) GetAll();
        (bool, string?, UserReview?) GetById(int UserReviewId);
        (bool, string?) Delete(int UserReviewId);

        // NEW: one page of reviews (filters are optional). toUtcExclusive: CreatedAt must be BEFORE it.
        // Empty result is not an error. Last value = total count before paging.
        (bool, string?, List<UserReview>?, int) GetPaged(int? rating, DateTime? fromUtc, DateTime? toUtcExclusive, int page, int pageSize);
    }
}
