using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IAvailabilityBlockRepository
    {
        (bool Success, string Message, AvailabilityBlock? Data) GetByDisputeResolutionId(int disputeResolutionId);

        (bool Success, string Message, List<AvailabilityBlock> Data, int TotalCount) Search(
            int? rentalUnitId, BlockType? blockType, int page, int pageSize);

        (bool Success, string Message) Add(AvailabilityBlock block);
    }
}