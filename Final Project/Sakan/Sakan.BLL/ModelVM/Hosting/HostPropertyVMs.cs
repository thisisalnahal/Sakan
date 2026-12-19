
using System.ComponentModel.DataAnnotations;
using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.ModelVM.Hosting
{
    public class AmenityChoiceVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Icon { get; set; }
    }

    public class HostPropertyListItemVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;
        public string? GenderPreference { get; set; }
        public string? City { get; set; }
        public string? Governorate { get; set; }
        public int UnitsCount { get; set; }
        public bool IsActive { get; set; }
        public string ApprovalStatus { get; set; } = "Pending"; // NEW
    }

    public class HostPropertyListVM
    {
        public List<HostPropertyListItemVM> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();
    }

    public class HostPropertyFormVM
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a property type.")]
        public string PropertyType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a rental mode.")]
        public string RentalMode { get; set; } = string.Empty;

        public string? GenderPreference { get; set; }

        
        [Required, StringLength(100)]
        public string Country { get; set; } = "Egypt";

        [StringLength(100)]
        public string? Governorate { get; set; }

        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;

        [StringLength(100)]
        public string? District { get; set; }

        [StringLength(200)]
        public string? Street { get; set; }

        [StringLength(20)]
        public string? BuildingNumber { get; set; }

        [StringLength(20)]
        public string? PostalCode { get; set; }

        [StringLength(20)]
        public string? ApartmentNumber { get; set; }

        public int? FloorNumber { get; set; }

        [Range(typeof(decimal), "-90", "90")]
        public decimal Latitude { get; set; }

        [Range(typeof(decimal), "-180", "180")]
        public decimal Longitude { get; set; }

        // Set by the map on the host form. The server re-checks the point, it never trusts it.
        [StringLength(300), RegularExpression(@"^[A-Za-z0-9_\-]*$", ErrorMessage = "Invalid place ID.")]
        public string? PlaceId { get; set; }

        [StringLength(500)]
        public string? MapLink { get; set; }

        [StringLength(500)]
        public string? AdditionalDetails { get; set; }

        public List<int> AmenityIds { get; set; } = new();

        // Used only when creating a property that is rented as a whole: its single unit is created with it.
        [Range(1, 50)]
        public int? MaxGuests { get; set; }

        [Range(0, 50)]
        public int? Bedrooms { get; set; }

        [Range(0, 50)]
        public int? Bathrooms { get; set; }

        [Range(typeof(decimal), "0.01", "100000")]
        public decimal? AreaSqm { get; set; }

        public string? FurnishingStatus { get; set; }

        
        public bool CanChangeRentalMode { get; set; } = true;
        public bool CanChangeGender { get; set; } = true;

        
        public List<string> PropertyTypes { get; set; } = new();
        public List<string> RentalModes { get; set; } = new();
        public List<string> Genders { get; set; } = new();
        public List<string> FurnishingOptions { get; set; } = new();
        public List<AmenityChoiceVM> Amenities { get; set; } = new();
    }

    public class HostUnitRowVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
        public int MaxGuests { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public string FurnishingStatus { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<string> Amenities { get; set; } = new();

        // Listing progress of this unit: Listing, Pricing, Photos, Review or Live.
        public int ListingId { get; set; }
        public string? ListingStatusName { get; set; }
        public string NextStep { get; set; } = "Listing";
        public int StepsDone { get; set; }
        public int StepsTotal { get; set; } = 4;
    }

    public class HostSpaceVM
    {
        public string Name { get; set; } = string.Empty;
        public string SpaceType { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class HostPropertyDetailsVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;
        public string? GenderPreference { get; set; }
        public bool IsActive { get; set; }
        public bool HasActiveBookings { get; set; }
        public bool CanAddUnit { get; set; }
        public string ApprovalStatus { get; set; } = "Pending"; // NEW
        public ExactAddressVM? Address { get; set; }
        public List<HostUnitRowVM> Units { get; set; } = new();
        public List<HostSpaceVM> SharedSpaces { get; set; } = new();
        public List<AmenityChoiceVM> Amenities { get; set; } = new();
    }
}
