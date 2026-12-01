using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BlockManagementService : IBlockManagementService
    {
        private readonly IAvailabilityBlockRepository _blockRepo;
        private readonly IBookingRepository _bookingRepo;
        private readonly IAuditService _auditService;

        public BlockManagementService(
            IAvailabilityBlockRepository blockRepo,
            IBookingRepository bookingRepo,
            IAuditService auditService)
        {
            _blockRepo = blockRepo;
            _bookingRepo = bookingRepo;
            _auditService = auditService;
        }

        public (bool Success, string Message, List<BlockListItemVM> Data, int TotalCount) Search(
            int? rentalUnitId, BlockType? blockType, int page, int pageSize)
        {
            var result = _blockRepo.Search(rentalUnitId, blockType, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<BlockListItemVM>(), 0);

            var items = result.Data.Select(b => new BlockListItemVM
            {
                Id = b.Id,
                RentalUnitId = b.RentalUnitId,
                UnitName = b.RentalUnit?.Name ?? string.Empty,
                BlockType = b.BlockType,
                StartDate = b.StartDate,
                EndDate = b.EndDate,
                Reason = b.Reason,
                CreatedAt = b.CreatedAt
            }).ToList();

            return (true, "", items, result.TotalCount);
        }

        public (bool Success, string Message) AddManualBlock(int rentalUnitId, DateTime startUtc, DateTime endUtc,
            string reason, string adminId)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Reason is required.");

            if (endUtc <= startUtc)
                return (false, "End date must be after start date.");

            var conflict = _bookingRepo.HasConflict(rentalUnitId, startUtc, endUtc);
            if (!conflict.Success)
                return (false, conflict.Message);
            if (conflict.Data)
                return (false, "The dates overlap an existing booking.");

            var block = new AvailabilityBlock
            {
                RentalUnitId = rentalUnitId,
                StartDate = startUtc,
                EndDate = endUtc,
                BlockType = BlockType.AdminBlock,
                Reason = reason,
                CreatedById = adminId,
                CreatedAt = DateTime.UtcNow
            };

            var add = _blockRepo.Add(block);
            if (!add.Success)
                return add;
            var audit = _auditService.Log(adminId, "AdminBlockAdded", "AvailabilityBlock", block.Id.ToString(), reason);
            if (!audit.Success)
                return (true, "Block added. (audit log failed: " + audit.Message + ")");

            return (true, "Block added.");
        }

        public (bool Success, string Message) RemoveManualBlock(int blockId, string adminId)
        {
            var get = _blockRepo.GetById(blockId);
            if (!get.Success || get.Data == null)
                return (false, string.IsNullOrWhiteSpace(get.Message) ? "Block not found." : get.Message);

            var block = get.Data;

         
          
            if (block.BlockType != BlockType.AdminBlock)
                return (false, "Only manual blocks can be removed.");

            var remove = _blockRepo.Remove(block);
            if (!remove.Success)
                return remove;

            var audit = _auditService.Log(adminId, "AdminBlockRemoved", "AvailabilityBlock", blockId.ToString(), block.Reason ?? string.Empty);
            if (!audit.Success)
                return (true, "Block removed. (audit log failed: " + audit.Message + ")");

            return (true, "Block removed.");
        }
    }
}