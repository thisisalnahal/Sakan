namespace Sakan.BLL.Service.Abstraction
{
    public interface IAvailabilityService
    {
        Task<(bool Success, string Message, bool Data)> IsAvailable(int rentalUnitId, DateTime fromUtc, DateTime toUtc);

        (bool Success, string Message, List<string> Data) GetBlockedNights(int rentalUnitId);
    }
}