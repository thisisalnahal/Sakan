using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;
using VStatus = Sakan.DAL.Enums.IdentityVerification.Status;

namespace Sakan.BLL.Service.Implementation
{
    internal class DashboardService : IDashboardService
    {
        private readonly IApplicationUserRepo _users;
        private readonly IIdentityVerificationRepo _verifications;
        private readonly IAuditLogRepo _logs;

        // When the other modules deliver their GetStats() services, inject them here
        // (IPropertiesStatsService, IBookingsStatsService, IFinanceStatsService, ITrustStatsService).

        public DashboardService(
            IApplicationUserRepo users,
            IIdentityVerificationRepo verifications,
            IAuditLogRepo logs)
        {
            _users = users;
            _verifications = verifications;
            _logs = logs;
        }

        public (bool Success, string Message, DashboardVM Data) Get()
        {
            var vm = new DashboardVM();

            var (usersOk, _, _, totalUsers) = _users.Search(null, null, 1, 1);
            var (activeOk, _, _, activeUsers) = _users.Search(null, true, 1, 1);
            var (pendingOk, _, _, pending) = _verifications.GetPaged(VStatus.Pending, 1, 1);
            var (logsOk, _, recent, totalLogs) = _logs.GetPaged(null, null, null, null, 1, 5);

            vm.Cards.Add(new StatItem { Label = "Users", Value = usersOk ? totalUsers.ToString() : "-", Url = "/AdminUsers" });
            vm.Cards.Add(new StatItem { Label = "Active users", Value = activeOk ? activeUsers.ToString() : "-", Url = "/AdminUsers?isActive=true" });
            vm.Cards.Add(new StatItem { Label = "Pending verifications", Value = pendingOk ? pending.ToString() : "-", Url = "/AdminVerifications?status=Pending" });
            vm.Cards.Add(new StatItem { Label = "Audit entries", Value = logsOk ? totalLogs.ToString() : "-", Url = "/AdminAuditLog" });

            // Add the cards of the other modules here, one line each, for example:
            // vm.Cards.AddRange(_properties.GetStats());

            if (logsOk)
            {
                foreach (var log in recent)
                {
                    vm.RecentActivity.Add(new AuditRowVM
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
            }

            return (true, "", vm);
        }
    }
}