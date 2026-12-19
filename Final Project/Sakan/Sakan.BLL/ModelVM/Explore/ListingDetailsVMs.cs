using Sakan.BLL.ModelVM.Profiles;

namespace Sakan.BLL.ModelVM.Explore
{
    public class PriceOptionVM
    {
        public string Period { get; set; } = string.Empty;
        public decimal Amount { get; set; }

        // Effective stay limits for this rental type, in units of the type.
        public int MinUnits { get; set; } = 1;
        public int MaxUnits { get; set; } = 1;
    }

    public class PolicyRuleLineVM
    {
        public int MinHoursBeforeCheckIn { get; set; }
        public decimal RefundPercentage { get; set; }
    }

    public class DetailsSpaceVM
    {
        public string Name { get; set; } = string.Empty;
        public string SpaceType { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class ResidentVM
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsIdentityVerified { get; set; }
        public RatingVM Rating { get; set; } = new();
    }

    public class ReviewVM
    {
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } 
        public string ReviewerName { get; set; } = string.Empty;
    }

    public class ListingDetailsVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Currency { get; set; } = "EGP";
        
        public string Area { get; set; } = string.Empty;

        // The map for the location card, built by the service. Before a booking is confirmed it
        // holds a softened point, never the exact door; null when there is no address at all.
        public MapFrameVM? Map { get; set; }

        public string PropertyTitle { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;
        public string? GenderLabel { get; set; }
        
        public string UnitName { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
        public int MaxGuests { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public decimal? AreaSqm { get; set; }
        public string FurnishingStatus { get; set; } = string.Empty;
        public string CheckInTime { get; set; } = string.Empty;
        public string CheckOutTime { get; set; } = string.Empty;
        public int? MinStayDays { get; set; }
        public int? MaxStayDays { get; set; }
        public bool RequiresHostApproval { get; set; }
        public decimal SecurityDepositAmount { get; set; }
        public List<int> ImageIds { get; set; } = new();
        public List<PriceOptionVM> Prices { get; set; } = new();
        public List<AmenityOptionVM> BuildingAmenities { get; set; } = new();
        public List<AmenityOptionVM> UnitAmenities { get; set; } = new();
        public List<AmenityOptionVM> Amenities { get; set; } = new();
        public List<DetailsSpaceVM> SharedSpaces { get; set; } = new();
        public string PolicyName { get; set; } = string.Empty;
        public string PolicyDescription { get; set; } = string.Empty;
        public List<PolicyRuleLineVM> PolicyRules { get; set; } = new();
        public string HostId { get; set; } = string.Empty;
        public PublicProfileVM Host { get; set; } = new();
        public RatingVM Rating { get; set; } = new();
        public List<ResidentVM> Residents { get; set; } = new();
        public List<ReviewVM> Reviews { get; set; } = new();
        
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public int NumberOfGuests { get; set; } = 1;
        public string? SelectedPeriod { get; set; }
        public int? SelectedUnits { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsOwner { get; set; }
        public string? BlockedReason { get; set; }
        public bool? IsAvailable { get; set; }
        public List<string> BlockedNights { get; set; } = new();


        public PriceQuoteVM? Quote { get; set; }
        public string? QuoteMessage { get; set; }
        public bool CanBookNow { get; set; }
    }
}
