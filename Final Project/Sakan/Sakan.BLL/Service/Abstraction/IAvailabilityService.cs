namespace Sakan.BLL.Service.Abstraction
{
    public interface IAvailabilityService
    {
        Task<(bool Success, string Message, bool Data)> IsAvailable(int rentalUnitId, DateTime fromUtc, DateTime toUtc);
    }
}