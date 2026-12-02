using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.ViewModels.Properties;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class PropertyService : IPropertyService
    {
        private const int PageSize = 10;
        private readonly IPropertyRepository _repo;
        private readonly IAuditService _audit;

        public PropertyService(IPropertyRepository repo, IAuditService audit)
        {
            _repo = repo;
            _audit = audit;
        }

        public (bool Success, string Message, PropertyListViewModel? Data) GetList(string? governorate, string? propertyType, bool? isActive, int page)
        {
            try
            {
                if (page < 1) page = 1;

                PropertyType? type = null;
                if (!string.IsNullOrWhiteSpace(propertyType)
                    && Enum.TryParse<PropertyType>(propertyType, true, out var parsed)
                    && Enum.IsDefined(typeof(PropertyType), parsed))
                {
                    type = parsed;
                }

                var (items, total) = _repo.GetPaged(governorate, type, isActive, page, PageSize);

                var vm = new PropertyListViewModel
                {
                    Governorate = governorate,
                    PropertyType = type?.ToString(),
                    IsActive = isActive,
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Governorates = _repo.GetGovernorates(),
                    PropertyTypes = Enum.GetNames<PropertyType>().ToList(),
                    Items = items.Select(p => new PropertyListItemViewModel
                    {
                        Id = p.Id,
                        Title = p.Title,
                        HostName = p.Host?.FullName ?? string.Empty,
                        PropertyType = p.PropertyType.ToString(),
                        RentalMode = p.RentalMode.ToString(),
                        GenderPreference = p.GenderPreference?.ToString(),
                        City = p.PropertyAddress?.City,
                        Governorate = p.PropertyAddress?.Governorate,
                        UnitsCount = p.RentalUnits.Count,
                        IsActive = p.IsActive,
                        CreatedAt = p.CreatedAt
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, PropertyDetailsViewModel? Data) GetDetails(int id)
        {
            try
            {
                var p = _repo.GetDetails(id);
                if (p == null)
                    return (false, "Property not found.", null);

                var vm = new PropertyDetailsViewModel
                {
                    Id = p.Id,
                    Title = p.Title,
                    Description = p.Description,
                    PropertyType = p.PropertyType.ToString(),
                    RentalMode = p.RentalMode.ToString(),
                    GenderPreference = p.GenderPreference?.ToString(),
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    HostId = p.HostId,
                    HostName = p.Host?.FullName ?? string.Empty,
                    HostEmail = p.Host?.Email,
                    // exact address is visible to the Admin
                    Address = p.PropertyAddress == null ? null : new PropertyAddressViewModel
                    {
                        Country = p.PropertyAddress.Country,
                        City = p.PropertyAddress.City,
                        Governorate = p.PropertyAddress.Governorate,
                        District = p.PropertyAddress.District,
                        Street = p.PropertyAddress.Street,
                        BuildingNumber = p.PropertyAddress.BuildingNumber,
                        PostalCode = p.PropertyAddress.PostalCode,
                        ApartmentNumber = p.PropertyAddress.ApartmentNumber,
                        FloorNumber = p.PropertyAddress.FloorNumber,
                        Latitude = p.PropertyAddress.Latitude,
                        Longitude = p.PropertyAddress.Longitude,
                        AdditionalDetails = p.PropertyAddress.AdditionalDetails
                    },
                    Units = p.RentalUnits.Select(u => new RentalUnitViewModel
                    {
                        Id = u.Id,
                        Name = u.Name,
                        UnitType = u.UnitType.ToString(),
                        Description = u.Description,
                        MaxGuests = u.MaxGuests,
                        Bedrooms = u.Bedrooms,
                        Bathrooms = u.Bathrooms,
                        AreaSqm = u.AreaSqm,
                        FurnishingStatus = u.FurnishingStatus.ToString(),
                        IsActive = u.IsActive,
                        Amenities = u.UnitAmenities.Select(ua => ua.Amenity.Name).ToList()
                    }).ToList(),
                    SharedSpaces = p.SharedSpaces.Select(s => new SharedSpaceViewModel
                    {
                        Name = s.Name,
                        SpaceType = s.SpaceType.ToString(),
                        Description = s.Description
                    }).ToList(),
                    Amenities = p.PropertyAmenities.Select(pa => new PropertyAmenityViewModel
                    {
                        Name = pa.Amenity.Name,
                        Category = pa.Amenity.Category,
                        Icon = pa.Amenity.Icon
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message) ToggleActive(int id, string adminId)
        {
            var property = _repo.GetDetails(id);
            if (property == null)
                return (false, "Property not found.");

            var newState = !property.IsActive;
            var result = _repo.SetActive(id, newState);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the property status.");

            _audit.Log(adminId, newState ? "ActivateProperty" : "DeactivateProperty",
                nameof(Property), id.ToString(), $"Title={property.Title}");
            return (true, newState ? "Property activated." : "Property deactivated.");
        }
    }
}
