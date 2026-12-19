
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.ModelVM.Explore
{
    public class ExploreFilterVM
    {
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public string? Location { get; set; }
        public string? PropertyType { get; set; }
        public string? UnitType { get; set; }
        public int? Guests { get; set; }
        public List<int> AmenityIds { get; set; } = new();
        public string? Gender { get; set; } 
        public string? Period { get; set; } 
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? Sort { get; set; }
        public DateTime? CheckIn { get; set; } 
        public DateTime? Checkout { get; set; }
        public int Page { get; set; } = 1;
    }

    public class AmenityOptionVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Icon { get; set; }
    }

    public class ExploreVM
    {
        public ExploreFilterVM Filter { get; set; } = new();
        public List<ListingCardVM> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();
        public string? Notice { get; set; }

        
        public List<string> Governorates { get; set; } = new();
        // Cities of the chosen governorate. Empty until a governorate is picked.
        public List<string> Cities { get; set; } = new();
        // The whole governorate -> cities map, so the city dropdown can follow the governorate
        // without another request.
        public Dictionary<string, List<string>> CitiesByGovernorate { get; set; } = new();
        public List<string> PropertyTypes { get; set; } = new();
        public List<string> UnitTypes { get; set; } = new();
        public List<string> Genders { get; set; } = new();
        public List<string> Periods { get; set; } = new();
        public List<AmenityOptionVM> Amenities { get; set; } = new();
    }
}

