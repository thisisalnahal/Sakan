using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class RefundRuleService : IRefundRuleService
    {
        private readonly ICancellationPolicyRepository _policies;

        public RefundRuleService(ICancellationPolicyRepository policies)
        {
            _policies = policies;
        }

        public (bool Success, string Message, decimal RefundPercentage) GetRefundPercentage(int cancellationPolicyId, double hoursBeforeCheckIn)
        {
            try
            {
                var policy = _policies.GetByIdWithRules(cancellationPolicyId);

                if (policy == null)
                    return (false, "Cancellation policy not found.", 0m);

                
                var rule = policy.CancellationPolicyRules
                    .Where(r => r.MinHoursBeforeCheckIn <= hoursBeforeCheckIn)
                    .OrderByDescending(r => r.MinHoursBeforeCheckIn)
                    .FirstOrDefault();

                return (true, string.Empty, rule?.RefundPercentage ?? 0m);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, 0m);
            }
        }
    }
}

