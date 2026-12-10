using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AvailabilityService : IAvailabilityService
    {
        private readonly IBookingRepository _bookingRepo;
        private readonly IAvailabilityBlockRepository _blockRepo;

        public AvailabilityService(IBookingRepository bookingRepo, IAvailabilityBlockRepository blockRepo)
        {
            _bookingRepo = bookingRepo;
            _blockRepo = blockRepo;
        }

        public Task<(bool Success, string Message, bool Data)> IsAvailable(int rentalUnitId, DateTime fromUtc, DateTime toUtc)
        {
            if (toUtc <= fromUtc)
                return Task.FromResult((false, "End date must be after start date.", false));

            var bookingConflict = _bookingRepo.HasConflict(rentalUnitId, fromUtc, toUtc);
            if (!bookingConflict.Success)
                return Task.FromResult((false, bookingConflict.Message, false));
            if (bookingConflict.Data)
                return Task.FromResult((true, "Dates overlap an existing booking.", false));

            var blockConflict = _blockRepo.HasOverlap(rentalUnitId, fromUtc, toUtc);
            if (!blockConflict.Success)
                return Task.FromResult((false, blockConflict.Message, false));
            if (blockConflict.Data)
                return Task.FromResult((true, "Dates are blocked by the host or admin.", false));

            return Task.FromResult((true, "", true));
        }
    }
}