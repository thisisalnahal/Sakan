using Sakan.BLL.ViewModels.Properties;

namespace Sakan.BLL.Services.Abstraction
{
    public interface IPropertyService
    {
        (bool Success, string Message, PropertyListViewModel? Data) GetList(string? governorate, string? propertyType, bool? isActive, int page);
        (bool Success, string Message, PropertyDetailsViewModel? Data) GetDetails(int id);
        (bool Success, string Message) ToggleActive(int id, string adminId);
    }
}

