using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IPropertyRepository
    {
        (List<Property> Items, int TotalCount) GetPaged(string? governorate, PropertyType? propertyType, bool? isActive, int page, int pageSize);
        Property? GetDetails(int id);
        List<string> GetGovernorates();
        int Count(bool? isActive = null);
        int CountUnits();

        (bool HasError, string? Error) SetActive(int id, bool isActive);
        PropertyAddress? GetAddress(int propertyId); 
    }
}


