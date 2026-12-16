using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.ViewModels.Properties
{
    public class PropertyListItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;
        public string? GenderPreference { get; set; }
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public int UnitsCount { get; set; }
        public bool IsActive { get; set; }
        public string ApprovalStatus { get; set; } = "Pending"; // NEW
        public DateTime CreatedAt { get; set; } // UTC
    }

    public class PropertyListViewModel
    {
        public List<PropertyListItemViewModel> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();

        // current filters
        public string? Governorate { get; set; }
        public string? PropertyType { get; set; }
        public bool? IsActive { get; set; }
        public string? ApprovalStatus { get; set; } // NEW

        // dropdown options
        public List<string> Governorates { get; set; } = new();
        public List<string> PropertyTypes { get; set; } = new();
    }

    public class PropertyAddressViewModel
    {
        public string Country { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Governorate { get; set; }
        public string? District { get; set; }
        public string? Street { get; set; }
        public string? BuildingNumber { get; set; }
        public string? PostalCode { get; set; }
        public string? ApartmentNumber { get; set; }
        public int? FloorNumber { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string? AdditionalDetails { get; set; }
    }

    public class RentalUnitViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int MaxGuests { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public decimal? AreaSqm { get; set; }
        public string FurnishingStatus { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<string> Amenities { get; set; } = new();
    }

    public class SharedSpaceViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string SpaceType { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class PropertyAmenityViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Icon { get; set; }
    }

    public class PropertyDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;
        public string? GenderPreference { get; set; }
        public bool IsActive { get; set; }
        public string ApprovalStatus { get; set; } = "Pending"; // NEW
        public DateTime CreatedAt { get; set; } // UTC
        public DateTime UpdatedAt { get; set; } // UTC
        public string HostId { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public string? HostEmail { get; set; }
        public PropertyAddressViewModel? Address { get; set; }
        public List<RentalUnitViewModel> Units { get; set; } = new();
        public List<SharedSpaceViewModel> SharedSpaces { get; set; } = new();
        public List<PropertyAmenityViewModel> Amenities { get; set; } = new();
    }
}