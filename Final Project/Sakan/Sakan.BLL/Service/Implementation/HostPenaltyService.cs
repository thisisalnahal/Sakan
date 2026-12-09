using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostPenaltyService : IHostPenaltyService
    {
        private readonly IFinanceBookingRepository _bookings;
        private readonly IHostPenaltyRepository _penalties;
        private readonly IOptions<PlatformOptions> _options;

        public HostPenaltyService(IFinanceBookingRepository bookings, IHostPenaltyRepository penalties,
            IOptions<PlatformOptions> options)
        {
            _bookings = bookings; _penalties = penalties; _options = options;
        }

        public (bool Success, string Message) CreateForHostCancellation(int bookingId, double hoursBeforeCheckIn) =>
            CreateAsync(bookingId, hoursBeforeCheckIn).GetAwaiter().GetResult();

        private async Task<(bool, string)> CreateAsync(int bookingId, double hours)
        {
            if (await _penalties.GetByCancelledBookingIdAsync(bookingId) is not null)
                return (true, "Penalty already exists for this booking.");

            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");

            var h = Math.Max(0, hours);
            var tiers = _options.Value.HostPenaltyTiers;
            // the tier with the biggest threshold that is <= hours remaining
            var tier = tiers.Where(t => t.MinHoursBeforeCheckIn <= h)
                            .OrderByDescending(t => t.MinHoursBeforeCheckIn).FirstOrDefault()
                       ?? tiers.OrderBy(t => t.MinHoursBeforeCheckIn).FirstOrDefault();
            if (tier is null) return (false, "No host penalty tiers are configured.");

            var amount = MoneyMath.Percent(info.RentalAmount, tier.PenaltyRate);
            if (amount <= 0) return (true, "No penalty applies.");

            await _penalties.AddAsync(new HostPenalty
            {
                HostId = info.HostId,
                CancelledBookingId = bookingId,
                Amount = amount,
                RemainingAmount = amount,
                Status = HostPenaltyStatus.Open,
                CreatedAt = DateTime.UtcNow
            });
            await _penalties.SaveChangesAsync();
            return (true, $"Penalty of {amount:0.00} created.");
        }
    }
}
