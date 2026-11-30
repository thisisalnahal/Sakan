using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.ViewModels.Finance;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PenaltyService : IPenaltyService
    {
        private readonly IHostPenaltyRepository _penalties;
        private readonly IAuditService _audit;

        public PenaltyService(IHostPenaltyRepository penalties, IAuditService audit)
        {
            _penalties = penalties;
            _audit = audit;
        }

        public async Task<PenaltyIndexVM> GetIndexAsync(string? status, string? hostQuery, int page)
        {
            page = FinanceHelpers.NormalizePage(page);
            var paging = new PagingInfo { Page = page };
            var (items, total) = await _penalties.GetPagedAsync(
                FinanceHelpers.ParseEnum<HostPenaltyStatus>(status), hostQuery, page, paging.PageSize);
            paging.TotalCount = total;

            return new PenaltyIndexVM
            {
                Items = items.Select(p => new PenaltyRowVM
                {
                    Id = p.Id,
                    HostName = p.Host?.FullName ?? string.Empty,
                    HostEmail = p.Host?.Email ?? string.Empty,
                    CancelledBookingId = p.CancelledBookingId,
                    Amount = p.Amount,
                    RemainingAmount = p.RemainingAmount,
                    Status = p.Status.ToString(),
                    DeductionsCount = p.Deductions.Count,
                    CreatedAtUtc = p.CreatedAt,
                    CanWaive = p.Status == HostPenaltyStatus.Open
                }).ToList(),
                Paging = paging,
                Status = status,
                HostQuery = hostQuery
            };
        }

        public async Task<(bool Success, string Message)> WaiveAsync(int id, string? reason, string adminId)
        {
            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason)) return (false, "A reason is required to waive a penalty.");
            if (reason.Length > 500) return (false, "The reason is too long (500 characters max).");

            try
            {
                var penalty = await _penalties.GetByIdAsync(id);
                if (penalty is null) return (false, "Penalty not found.");
                if (penalty.Status == HostPenaltyStatus.Waived) return (true, "This penalty was already waived.");
                if (penalty.Status != HostPenaltyStatus.Open) return (false, $"Only Open penalties can be waived (current: {penalty.Status}).");

                penalty.Status = HostPenaltyStatus.Waived;
                await _penalties.SaveChangesAsync();

                _audit.Log(adminId, "WaivePenalty", nameof(HostPenalty), penalty.Id.ToString(),
                    $"Reason: {reason}. Remaining amount at waive time: {penalty.RemainingAmount:0.00}");
                return (true, "Penalty waived.");
            }
            catch (Exception ex)
            {
                return (false, "Could not waive the penalty: " + ex.GetBaseException().Message);
            }
        }
    }
}