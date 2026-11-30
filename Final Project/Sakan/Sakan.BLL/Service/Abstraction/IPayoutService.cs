using Sakan.BLL.ViewModels.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IPayoutService
    {
        Task<PayoutIndexVM> GetIndexAsync(string? status, string? type, string? hostQuery, int page);
        Task<PayoutDetailsVM?> GetDetailsAsync(int id);
        Task<(bool Success, string Message)> ReleaseAsync(int id, string adminId);
    }
}