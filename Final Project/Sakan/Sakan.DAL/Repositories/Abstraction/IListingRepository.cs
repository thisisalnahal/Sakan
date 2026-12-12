using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Listing;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IListingRepository
    {
        (bool Success, string Message, Listing? Data) GetById(int id);

        
        (bool Success, string Message, Listing? Data) GetDetails(int id);

        (bool Success, string Message, List<Listing> Data, int TotalCount) Search(
            ListingStatus? status, string? term, int page, int pageSize);
        (bool Success, string Message, string? Data) GetHostId(int listingId);

        (bool Success, string Message) UpdateStatus(int id, ListingStatus status);
    }
}