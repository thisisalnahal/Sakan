using Sakan.BLL.ModelVM.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostEarningsService
    {
        Task<HostEarningsVM> GetAsync(string hostId);
    }
}
