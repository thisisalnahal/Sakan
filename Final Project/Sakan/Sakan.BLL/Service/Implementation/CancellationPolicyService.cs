using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Properties;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Services.Implementation
{
    public class CancellationPolicyService : ICancellationPolicyService
    {
        private const int PageSize = 10;
        private readonly ICancellationPolicyRepository _repo;
        private readonly IAuditService _audit;

        public CancellationPolicyService(ICancellationPolicyRepository repo, IAuditService audit)
        {
            _repo = repo;
            _audit = audit;
        }

        public (bool Success, string Message, PolicyListViewModel? Data) GetList(bool? isActive, int page)
        {
            try
            {
                if (page < 1) page = 1;
                var (items, total) = _repo.GetPaged(isActive, page, PageSize);

                var vm = new PolicyListViewModel
                {
                    IsActive = isActive,
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Items = items.Select(p => new PolicyListItemViewModel
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Description = p.Description,
                        IsActive = p.IsActive,
                        RulesCount = p.CancellationPolicyRules.Count,
                        IsUsed = _repo.IsUsed(p.Id)
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, PolicyDetailsViewModel? Data) GetDetails(int id)
        {
            try
            {
                var policy = _repo.GetByIdWithRules(id);
                if (policy == null)
                    return (false, "Policy not found.", null);

                var vm = new PolicyDetailsViewModel
                {
                    Id = policy.Id,
                    Name = policy.Name,
                    Description = policy.Description,
                    IsActive = policy.IsActive,
                    IsUsed = _repo.IsUsed(policy.Id),
                    Rules = policy.CancellationPolicyRules
                        .OrderByDescending(r => r.MinHoursBeforeCheckIn)
                        .Select(r => new PolicyRuleViewModel
                        {
                            MinHoursBeforeCheckIn = r.MinHoursBeforeCheckIn,
                            RefundPercentage = r.RefundPercentage
                        }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message) Create(PolicyFormViewModel model, string adminId)
        {
            var name = model.Name.Trim();
            var rules = model.Rules ?? new List<PolicyRuleViewModel>();

            if (_repo.NameExists(name))
                return (false, "A policy with this name already exists.");

            if (rules.Count == 0)
                return (false, "At least one rule is required.");

            if (rules.Any(r => r.MinHoursBeforeCheckIn < 0))
                return (false, "Hours before check-in cannot be negative.");

            if (rules.Any(r => r.RefundPercentage < 0 || r.RefundPercentage > 100))
                return (false, "Refund percentage must be between 0 and 100.");

            if (rules.GroupBy(r => r.MinHoursBeforeCheckIn).Any(g => g.Count() > 1))
                return (false, "Rule thresholds (hours) must not repeat.");

            if (!rules.Any(r => r.MinHoursBeforeCheckIn == 0))
                return (false, "A rule with 0 hours is required (it covers the time right before check-in).");

            var policy = new CancellationPolicy
            {
                Name = name,
                Description = model.Description.Trim(),
                IsActive = model.IsActive,
                CancellationPolicyRules = rules.Select(r => new CancellationPolicyRule
                {
                    MinHoursBeforeCheckIn = r.MinHoursBeforeCheckIn,
                    RefundPercentage = r.RefundPercentage
                }).ToList()
            };

            var result = _repo.CreateWithRules(policy);
            if (result.HasError)
                return (false, result.Error ?? "Could not create the policy.");

            _audit.Log(adminId, "CreateCancellationPolicy", nameof(CancellationPolicy), policy.Id.ToString(),
                $"Name={policy.Name}, Rules={rules.Count}");
            return (true, "Policy created successfully.");
        }

        public (bool Success, string Message) ToggleActive(int id, string adminId)
        {
            var policy = _repo.GetByIdWithRules(id);
            if (policy == null)
                return (false, "Policy not found.");

            var newState = !policy.IsActive;
            var result = _repo.SetActive(id, newState);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the policy status.");

            _audit.Log(adminId, newState ? "ActivateCancellationPolicy" : "DeactivateCancellationPolicy",
                nameof(CancellationPolicy), id.ToString(), $"Name={policy.Name}");
            return (true, newState ? "Policy activated." : "Policy deactivated.");
        }
    }
}

