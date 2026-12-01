using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface ICancellationPolicyRepository
    {
        (List<CancellationPolicy> Items, int TotalCount) GetPaged(bool? isActive, int page, int pageSize);
        CancellationPolicy? GetByIdWithRules(int id);
        bool NameExists(string name);
        bool IsUsed(int policyId);
        int Count(bool? isActive = null);

        // Saves the policy and all its rules in one SaveChanges
        (bool HasError, string? Error) CreateWithRules(CancellationPolicy policy);
        (bool HasError, string? Error) SetActive(int id, bool isActive);
    }
}


