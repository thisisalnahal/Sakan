namespace Sakan.BLL.Service.Abstraction
{
    public interface IBlockService
    {
        // Creates an AdminBlock on the unit. Idempotent: if a block with the
        // same disputeResolutionId exists, returns Success.
        (bool Success, string Message) AddAdminBlock(int rentalUnitId, DateTime startUtc, DateTime endUtc,
            string? reason, int disputeResolutionId, string adminId);
    }
}