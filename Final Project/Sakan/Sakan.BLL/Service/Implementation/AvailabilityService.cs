using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AvailabilityService : IAvailabilityService
    {
        public Task<(bool Success, string Message, bool Data)> IsAvailable(int rentalUnitId, DateTime fromUtc, DateTime toUtc)
        {
            return Task.FromResult<(bool, string, bool)>((false, "Not implemented yet", false));
        }
    }
}