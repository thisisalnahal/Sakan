using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.DAL.Entities
{
    public class ListingPrice
    {
        public int Id { get; set; }
        public int ListingId { get; set; }
        public PricingPeriod PricingPeriod { get; set; }
        public decimal Price { get; set; }

        // Stay limits for this rental type, in units of the type (nights, weeks, months, quarters, years).
        // Null MinUnits means 1; null MaxUnits means the platform maximum for the type.
        public int? MinUnits { get; set; }
        public int? MaxUnits { get; set; }

        
        public Listing Listing { get; set; } = null!;
    }
} 
