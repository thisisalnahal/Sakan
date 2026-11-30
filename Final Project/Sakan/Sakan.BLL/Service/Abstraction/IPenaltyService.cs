using Sakan.BLL.ModelVM.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IPenaltyService
    {
        Task<PenaltyIndexVM> GetIndexAsync(string? status, string? hostQuery, int page);
        Task<(bool Success, string Message)> WaiveAsync(int id, string? reason, string adminId);
    }
}