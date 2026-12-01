using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class HostPenaltyRepository : IHostPenaltyRepository
    {
        private readonly ApplicationDbContext _context;
        public HostPenaltyRepository(ApplicationDbContext context) => _context = context;

        public Task<HostPenalty?> GetByIdAsync(int id) =>
            _context.HostPenalties.FirstOrDefaultAsync(p => p.Id == id);

        public Task<HostPenalty?> GetByCancelledBookingIdAsync(int cancelledBookingId) =>
            _context.HostPenalties.FirstOrDefaultAsync(p => p.CancelledBookingId == cancelledBookingId);

        public Task<List<HostPenalty>> GetOpenByHostIdAsync(string hostId) =>
            _context.HostPenalties
                .Where(p => p.HostId == hostId && p.Status == HostPenaltyStatus.Open)
                .OrderBy(p => p.CreatedAt)
                .ToListAsync();

        public async Task AddAsync(HostPenalty penalty) =>
            await _context.HostPenalties.AddAsync(penalty);

        public async Task<(List<HostPenalty> Items, int TotalCount)> GetPagedAsync(
            HostPenaltyStatus? status, string? hostQuery, int page, int pageSize)
        {
            IQueryable<HostPenalty> q = _context.HostPenalties.AsNoTracking()
                .Include(p => p.Host).Include(p => p.Deductions);
            if (status.HasValue) q = q.Where(p => p.Status == status.Value);
            if (!string.IsNullOrWhiteSpace(hostQuery))
            {
                var s = hostQuery.Trim();
                q = q.Where(p => p.Host.FullName.Contains(s) || p.Host.Email.Contains(s));
            }

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, total);
        }

        public async Task<(int Count, decimal RemainingTotal)> GetOpenSummaryAsync()
        {
            var open = _context.HostPenalties.AsNoTracking().Where(p => p.Status == HostPenaltyStatus.Open);
            var count = await open.CountAsync();
            var sum = await open.SumAsync(p => p.RemainingAmount);
            return (count, sum);
        }

        public Task SaveChangesAsync() => _context.SaveChangesAsync();
    }
}