using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IHostPenaltyRepository
    {
        Task<HostPenalty?> GetByIdAsync(int id);
        Task<HostPenalty?> GetByCancelledBookingIdAsync(int cancelledBookingId);
        Task<List<HostPenalty>> GetOpenByHostIdAsync(string hostId);
        Task AddAsync(HostPenalty penalty);

        Task<(List<HostPenalty> Items, int TotalCount)> GetPagedAsync(
            HostPenaltyStatus? status, string? hostQuery, int page, int pageSize);
        Task<(int Count, decimal RemainingTotal)> GetOpenSummaryAsync();
        Task SaveChangesAsync();
    }
}