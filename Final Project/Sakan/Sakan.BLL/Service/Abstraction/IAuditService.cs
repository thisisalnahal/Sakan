namespace Sakan.BLL.Service.Abstraction
{
    public interface IAuditService
    {
        // Writes one AuditLog row. Call it after every admin action that changes data.
        (bool Success, string Message) Log(string adminId, string action, string entityType, string entityId, string? details);
    }
}