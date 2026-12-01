using Microsoft.AspNetCore.Identity;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AuditLogAdminService : IAuditLogAdminService
    {
        private const int PageSize = 15;
        private readonly IAuditLogRepo _logs;
        private readonly UserManager<ApplicationUser> _userManager;

        public AuditLogAdminService(IAuditLogRepo logs, UserManager<ApplicationUser> userManager)
        {
            _logs = logs;
            _userManager = userManager;
        }

        public async Task<(bool Success, string Message, GetAllAuditLogVM Data)> GetAll(
            string? actorId, string? entityType, DateTime? fromDate, DateTime? toDate, int page)
        {
            var vm = new GetAllAuditLogVM
            {
                ActorId = actorId,
                EntityType = entityType,
                FromDate = fromDate?.ToString("yyyy-MM-dd"),
                ToDate = toDate?.ToString("yyyy-MM-dd")
            };

            try
            {
                var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
                vm.Actors = admins
                    .OrderBy(a => a.FullName)
                    .Select(a => new AuditActorVM
                    {
                        Id = a.Id,
                        Name = string.IsNullOrWhiteSpace(a.FullName) ? (a.Email ?? a.Id) : a.FullName
                    })
                    .ToList();

                DateTime? fromUtc = fromDate.HasValue ? EgyptTime.ToUtc(fromDate.Value.Date) : null;
                DateTime? toUtc = toDate.HasValue ? EgyptTime.ToUtc(toDate.Value.Date.AddDays(1)) : null;

                if (page < 1) page = 1;
                var (ok, message, list, total) = _logs.GetPaged(actorId, entityType?.Trim(), fromUtc, toUtc, page, PageSize);
                if (!ok) return (false, message, vm);

                foreach (var log in list)
                {
                    vm.Items.Add(new AuditRowVM
                    {
                        Id = log.Id,
                        At = EgyptTime.Format(log.At),
                        Actor = log.Actor?.FullName ?? log.ActorId,
                        Action = log.Action,
                        EntityType = log.EntityType,
                        EntityId = log.EntityId,
                        Details = string.IsNullOrWhiteSpace(log.Details) ? "-" : log.Details
                    });
                }

                vm.Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total };
                return (true, "", vm);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, vm);
            }
        }
    }
}
