using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IDashboardService
    {
        (bool Success, string Message, DashboardVM Data) Get();
    }
}
