using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IAuditLogAdminService
    {
        Task<(bool Success, string Message, GetAllAuditLogVM Data)> GetAll(
            string? actorId, string? entityType, DateTime? fromDate, DateTime? toDate, int page);
    }
}
