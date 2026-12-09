using Sakan.BLL.ModelVM.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IDepositService
    {
        Task<DepositIndexVM> GetIndexAsync(string? status, int page);
        Task<(bool Success, string Message)> ReleaseAsync(int id, string? adminId);
    }
}