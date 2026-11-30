using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BlockService : IBlockService
    {
        private readonly IAvailabilityBlockRepository _blockRepo;
        private readonly IBookingRepository _bookingRepo;

        public BlockService(IAvailabilityBlockRepository blockRepo, IBookingRepository bookingRepo)
        {
            _blockRepo = blockRepo;
            _bookingRepo = bookingRepo;
        }

        public (bool Success, string Message) AddAdminBlock(int rentalUnitId, DateTime startUtc, DateTime endUtc,
            string? reason, int disputeResolutionId, string adminId)
        {
            if (endUtc <= startUtc)
                return (false, "End date must be after start date.");

          
            var existing = _blockRepo.GetByDisputeResolutionId(disputeResolutionId);
            if (existing.Success)
                return (true, "Block already exists for this resolution.");

            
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
                DisputeResolutionId = disputeResolutionId,
                CreatedAt = DateTime.UtcNow
            };

            return _blockRepo.Add(block);
        }
    }
}