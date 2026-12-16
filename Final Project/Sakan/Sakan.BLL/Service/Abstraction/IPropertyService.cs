using Sakan.BLL.ViewModels.Properties;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IPropertyService
    {
        (bool Success, string Message, PropertyListViewModel? Data) GetList(string? governorate, string? propertyType, bool? isActive, int page, string? approvalStatus = null); // MODIFIED
        (bool Success, string Message, PropertyDetailsViewModel? Data) GetDetails(int id);
        (bool Success, string Message) ToggleActive(int id, string adminId);
        (bool Success, string Message) SetApproval(int id, bool approve, string adminId); // NEW
    }
}