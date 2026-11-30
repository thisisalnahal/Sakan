using Sakan.BLL.ViewModels.Properties;

namespace Sakan.BLL.Services.Abstraction
{
    public interface IAmenityService
    {
        (bool Success, string Message, AmenityListViewModel? Data) GetList(string? search, bool? isActive, int page);
        (bool Success, string Message, AmenityFormViewModel? Data) GetForEdit(int id);
        (bool Success, string Message) Create(AmenityFormViewModel model, string adminId);
        (bool Success, string Message) Update(AmenityFormViewModel model, string adminId);
        (bool Success, string Message) ToggleActive(int id, string adminId);
    }
}

