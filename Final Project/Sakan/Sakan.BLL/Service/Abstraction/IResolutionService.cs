using Sakan.BLL.ModelVM.Trust;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IResolutionService
    {
    
        (bool Success, string Message, ResolveViewModel? Item) GetResolveForm(int disputeId);

        (bool Success, string Message) Resolve(ResolveViewModel model, string adminId);
    }
}