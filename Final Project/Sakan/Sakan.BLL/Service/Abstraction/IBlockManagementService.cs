using Sakan.BLL.ModelVM.Bookings;
using Sakan.DAL.Enums.AvailabilityBlock;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBlockManagementService
    {
        (bool Success, string Message, List<BlockListItemVM> Data, int TotalCount) Search(
            int? rentalUnitId, BlockType? blockType, int page, int pageSize);

        (bool Success, string Message) AddManualBlock(int rentalUnitId, DateTime startUtc, DateTime endUtc,
            string reason, string adminId);

        (bool Success, string Message) RemoveManualBlock(int blockId, string adminId);
    }
}