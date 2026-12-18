using Sakan.BLL.Helper;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AvailabilityService : IAvailabilityService
    {
        private const int CalendarDays = 365;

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

        public (bool Success, string Message, List<string> Data) GetBlockedNights(int rentalUnitId)
        {
            var today = EgyptTime.ToCairo(DateTime.UtcNow).Date;
            var fromUtc = EgyptTime.ToUtc(today);
            var lastDay = today.AddDays(CalendarDays);

            var bookings = _bookingRepo.GetBlockingRanges(rentalUnitId, fromUtc);
            if (!bookings.Success)
                return (false, bookings.Message, new List<string>());

            var blocks = _blockRepo.GetRanges(rentalUnitId, fromUtc);
            if (!blocks.Success)
                return (false, blocks.Message, new List<string>());

            var nights = new SortedSet<DateTime>();

            foreach (var range in bookings.Data.Concat(blocks.Data))
            {
                var first = EgyptTime.ToCairo(range.Start).Date;
                var checkOutDay = EgyptTime.ToCairo(range.End).Date; // the check-out day itself stays free

                for (var day = first < today ? today : first; day < checkOutDay && day < lastDay; day = day.AddDays(1))
                    nights.Add(day);
            }

            return (true, "", nights.Select(n => n.ToString("yyyy-MM-dd")).ToList());
        }
    }
}