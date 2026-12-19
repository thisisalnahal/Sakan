using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IPropertyRepository
    {
        (List<Property> Items, int TotalCount) GetPaged(string? governorate, PropertyType? propertyType, bool? isActive, int page, int pageSize, PropertyApprovalStatus? approvalStatus = null); // MODIFIED: new optional filter
        Property? GetDetails(int id);
        List<string> GetGovernorates();
        List<string> GetExploreGovernorates();
        // Cities of each governorate that has something to show, for the dependent city dropdown.
        Dictionary<string, List<string>> GetExploreCitiesByGovernorate();
        int Count(bool? isActive = null);
        int CountUnits();

        (bool HasError, string? Error) SetActive(int id, bool isActive);
        (bool HasError, string? Error) SetApprovalStatus(int id, PropertyApprovalStatus status); // NEW
        PropertyAddress? GetAddress(int propertyId);
    }
}