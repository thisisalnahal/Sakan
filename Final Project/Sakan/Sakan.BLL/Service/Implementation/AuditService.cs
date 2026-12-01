using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AuditService : IAuditService
    {
        private readonly IAuditLogRepo _repo;

        public AuditService(IAuditLogRepo repo)
        {
            _repo = repo;
        }

        public (bool Success, string Message) Log(string adminId, string action, string entityType, string entityId, string? details)
        {
            var log = new AuditLog
            {
                ActorId = adminId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                At = DateTime.UtcNow
            };

            return _repo.Add(log);
        }
    }
}