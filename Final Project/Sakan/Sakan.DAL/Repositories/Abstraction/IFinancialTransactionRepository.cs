using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IFinancialTransactionRepository
    {
        Task<FinancialTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey);
        Task<List<FinancialTransaction>> GetByBookingIdAsync(int bookingId);
        Task AddAsync(FinancialTransaction transaction);

        Task<(List<FinancialTransaction> Items, int TotalCount)> GetPagedAsync(
            TransactionType? type, TransactionStatus? status, int? bookingId,
            DateTime? fromUtc, DateTime? toUtc, int page, int pageSize);

        // Booking + authorization + deposit + payouts in one read-only query (ledger page / balance)
        Task<Booking?> GetBookingWithFinanceAsync(int bookingId);

        Task<int> CountAsync();
        Task SaveChangesAsync();
    }
}