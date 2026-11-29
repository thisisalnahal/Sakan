using Sakan.BLL.ViewModels.Properties;

namespace Sakan.BLL.Services.Abstraction
{
    public interface ICancellationPolicyService
    {
        (bool Success, string Message, PolicyListViewModel? Data) GetList(bool? isActive, int page);
        (bool Success, string Message, PolicyDetailsViewModel? Data) GetDetails(int id);
        (bool Success, string Message) Create(PolicyFormViewModel model, string adminId);
        (bool Success, string Message) ToggleActive(int id, string adminId);
    }
}

