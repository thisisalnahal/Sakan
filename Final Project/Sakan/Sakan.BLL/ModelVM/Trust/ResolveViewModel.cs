using System.ComponentModel.DataAnnotations;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.ModelVM.Trust
{
    public static class ResolutionDecision
    {
        public const string Upheld = "Upheld";
        public const string PartiallyUpheld = "PartiallyUpheld";
        public const string Rejected = "Rejected";

        public static readonly string[] All = { Upheld, PartiallyUpheld, Rejected };
    }

    public class ResolveViewModel
    {
       
        public int DisputeId { get; set; }

        [Required(ErrorMessage = "Choose a decision")]
        public string Decision { get; set; } = string.Empty;

        public decimal GuestRefundAmount { get; set; }
        public decimal HostReleaseAmount { get; set; }
        public decimal DepositCapturedAmount { get; set; }

        [Required(ErrorMessage = "Admin notes are required")]
        public string AdminNotes { get; set; } = string.Empty;

        public DateTime? BlockStartDate { get; set; }
        public DateTime? BlockEndDate { get; set; }

    
        public DisputeType DisputeType { get; set; }
        public DisputeStatus Status { get; set; }
        public int BookingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public decimal RentalAmount { get; set; }
        public decimal DepositRemaining { get; set; }
        public bool ResolutionPending { get; set; }
        public DisputeResolutionViewModel? ExistingResolution { get; set; }
    }
}