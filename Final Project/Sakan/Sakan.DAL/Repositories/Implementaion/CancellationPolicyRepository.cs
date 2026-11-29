using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementation
{
    public class CancellationPolicyRepository : ICancellationPolicyRepository
    {
        private readonly ApplicationDbContext Db;

        public CancellationPolicyRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public (List<CancellationPolicy> Items, int TotalCount) GetPaged(bool? isActive, int page, int pageSize)
        {
            var query = Db.CancellationPolicies
                .AsNoTracking()
                .Include(p => p.CancellationPolicyRules)
                .AsQueryable();

            if (isActive.HasValue)
                query = query.Where(p => p.IsActive == isActive.Value);

            var total = query.Count();
            var items = query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (items, total);
        }

        public CancellationPolicy? GetByIdWithRules(int id)
        {
            return Db.CancellationPolicies
                .AsNoTracking()
                .Include(p => p.CancellationPolicyRules)
                .FirstOrDefault(p => p.Id == id);
        }

        public bool NameExists(string name)
        {
            return Db.CancellationPolicies.Any(p => p.Name == name);
        }

        // A policy is "used" once any Listing or Booking points to it (it then becomes immutable)
        public bool IsUsed(int policyId)
        {
            return Db.Listings.Any(l => l.CancellationPolicyId == policyId)
                || Db.Bookings.Any(b => b.CancellationPolicyId == policyId);
        }

        public int Count(bool? isActive = null)
        {
            return isActive.HasValue
                ? Db.CancellationPolicies.Count(p => p.IsActive == isActive.Value)
                : Db.CancellationPolicies.Count();
        }

        public (bool HasError, string? Error) CreateWithRules(CancellationPolicy policy)
        {
            try
            {
                Db.CancellationPolicies.Add(policy); // rules are saved with it
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SetActive(int id, bool isActive)
        {
            try
            {
                var policy = Db.CancellationPolicies.Find(id);
                if (policy == null)
                    return (true, "Policy not found.");

                policy.IsActive = isActive;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}
