using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class FinancialTransactionRepository : IFinancialTransactionRepository
    {
        private readonly ApplicationDbContext _context;
        public FinancialTransactionRepository(ApplicationDbContext context) => _context = context;

        public Task<FinancialTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey) =>
            _context.FinancialTransactions.FirstOrDefaultAsync(t => t.IdempotencyKey == idempotencyKey);

        public Task<List<FinancialTransaction>> GetByBookingIdAsync(int bookingId) =>
            _context.FinancialTransactions
                .AsNoTracking()
                .Where(t => t.BookingId == bookingId)
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();

        public async Task AddAsync(FinancialTransaction transaction) =>
            await _context.FinancialTransactions.AddAsync(transaction);

        public async Task<(List<FinancialTransaction> Items, int TotalCount)> GetPagedAsync(
            TransactionType? type, TransactionStatus? status, int? bookingId,
            DateTime? fromUtc, DateTime? toUtc, int page, int pageSize)
        {
            IQueryable<FinancialTransaction> q = _context.FinancialTransactions.AsNoTracking();
            if (type.HasValue) q = q.Where(t => t.TransactionType == type.Value);
            if (status.HasValue) q = q.Where(t => t.Status == status.Value);
            if (bookingId.HasValue) q = q.Where(t => t.BookingId == bookingId.Value);
            if (fromUtc.HasValue) q = q.Where(t => t.CreatedAt >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(t => t.CreatedAt < toUtc.Value);

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, total);
        }

        public Task<Booking?> GetBookingWithFinanceAsync(int bookingId) =>
            _context.Bookings
                .AsNoTracking()
                .Include(b => b.PaymentAuthorization)
                .Include(b => b.SecurityDeposit)
                .Include(b => b.HostPayouts)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

        public Task<int> CountAsync() => _context.FinancialTransactions.CountAsync();

        public Task SaveChangesAsync() => _context.SaveChangesAsync();
    }
}