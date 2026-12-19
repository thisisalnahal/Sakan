
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Explore;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.RentalUnit;

namespace Sakan.DAL.Repositories.Abstraction
{
    public class ExploreFilter
    {
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public string? Location { get; set; }
        public PropertyType? PropertyType { get; set; }
        public UnitType? UnitType { get; set; }
        public int? Guests { get; set; }
        public List<int> AmenityIds { get; set; } = new();
        public GenderPreference? Gender { get; set; }
        public PricingPeriod? Period { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public ExploreSort Sort { get; set; } = ExploreSort.Recommended;
    }
}


public class ExploreRow
{
    public int ListingId { get; set; }
    public int RentalUnitId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? Governorate { get; set; }
    public string? District { get; set; }
    public PropertyType PropertyType { get; set; }
    public UnitType UnitType { get; set; }
    public int MaxGuests { get; set; }
    public GenderPreference? GenderPreference { get; set; }
    public string Currency { get; set; } = "EGP";
    public decimal? FromPrice { get; set; }

        public PricingPeriod? FromPeriod { get; set; }
    public int? PrimaryImageId { get; set; }
}

public class ImageAccessRow
{
    public string StorageKey { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public string HostId { get; set; } = string.Empty;
} 

