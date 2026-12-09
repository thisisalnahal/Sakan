namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostPenaltyService
    {
        (bool Success, string Message) CreateForHostCancellation(int bookingId, double hoursBeforeCheckIn);
    }
}
