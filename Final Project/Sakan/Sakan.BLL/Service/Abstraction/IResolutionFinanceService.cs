namespace Sakan.BLL.Service.Abstraction
{
    public interface IResolutionFinanceService
    {
        // Reads the DisputeResolution (written by M5) and posts the money movements.
        // Idempotent per disputeResolutionId: calling it twice never repeats a transaction.
        (bool Success, string Message) ApplyResolution(int disputeResolutionId, string adminId);
    }
}