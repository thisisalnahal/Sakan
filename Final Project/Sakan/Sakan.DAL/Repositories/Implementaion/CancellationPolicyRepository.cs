using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Sakan.DAL.Repositories.Implementaion
{
    public class CancellationPolicyRepository : ICancellationPolicyRepository
    {
        private readonly ApplicationDbContext _db;

        public CancellationPolicyRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (List<CancellationPolicy> Items, int TotalCount) GetPaged(bool? isActive, int page, int pageSize)
        {
            var query = _db.CancellationPolicies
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
            return _db.CancellationPolicies
                .AsNoTracking()
                .Include(p => p.CancellationPolicyRules)
                .FirstOrDefault(p => p.Id == id);
        }

        public bool NameExists(string name)
        {
            return _db.CancellationPolicies.Any(p => p.Name == name);
        }

        // A policy is "used" once any Listing or Booking points to it (it then becomes immutable)
        public bool IsUsed(int policyId)
        {
            return _db.Listings.Any(l => l.CancellationPolicyId == policyId)
                || _db.Bookings.Any(b => b.CancellationPolicyId == policyId);
        }

        public int Count(bool? isActive = null)
        {
            return isActive.HasValue
                ? _db.CancellationPolicies.Count(p => p.IsActive == isActive.Value)
                : _db.CancellationPolicies.Count();
        }

        public (bool HasError, string? Error) CreateWithRules(CancellationPolicy policy)
        {
            try
            {
                _db.CancellationPolicies.Add(policy); // rules are saved with it
                _db.SaveChanges();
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
                var policy = _db.CancellationPolicies.Find(id);
                if (policy == null)
                    return (true, "Policy not found.");

                policy.IsActive = isActive;
                _db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}
