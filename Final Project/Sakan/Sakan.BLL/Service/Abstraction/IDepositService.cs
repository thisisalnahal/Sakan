using Sakan.BLL.ViewModels.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IDepositService
    {
        Task<DepositIndexVM> GetIndexAsync(string? status, int page);
        Task<(bool Success, string Message)> ReleaseAsync(int id, string adminId);
    }
}