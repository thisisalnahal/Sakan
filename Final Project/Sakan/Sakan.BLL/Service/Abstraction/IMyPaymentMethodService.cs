using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IMyPaymentMethodService
    {
        (bool Success, string Message, List<PaymentMethodVM> Data) GetMine(string userId);
        (bool Success, string Message) Add(string userId, AddPaymentMethodVM vm);
        (bool Success, string Message) SetDefault(string userId, int id);
        (bool Success, string Message) Deactivate(string userId, int id);
        (bool Success, string Message) TopUp(string userId, int id, decimal amount);
    }
}