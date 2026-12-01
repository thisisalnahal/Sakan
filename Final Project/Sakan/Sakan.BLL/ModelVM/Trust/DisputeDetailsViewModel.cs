using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.ModelVM.Trust
{
    public class DisputeDetailsViewModel
    {
        public int Id { get; set; }
        public DisputeType DisputeType { get; set; }
        public DisputeCategory Category { get; set; }
        public DisputeStatus Status { get; set; }
        public string Description { get; set; } 
        public decimal? ClaimedAmount { get; set; }
        public string? CounterpartyResponse { get; set; }
        public DateTime? RespondedAt { get; set; }       
        public DateTime CreatedAt { get; set; }          
        public DateTime? ReviewDueAt { get; set; }      
        public string ReportedByName { get; set; } 
        public string ReportedByRole { get; set; } 
      
        public int BookingId { get; set; }
        public int RentalUnitId { get; set; }          
        public string ListingTitle { get; set; } 
        public string GuestName { get; set; }
        public string HostName { get; set; } 
        public DateTime CheckIn { get; set; }            
        public DateTime CheckOut { get; set; }           
        public string Currency { get; set; } 

     
        public decimal RentalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public decimal DepositCapturedAmount { get; set; }
        public decimal DepositRemaining => DepositAmount - DepositCapturedAmount;   

        public DisputeResolutionViewModel? Resolution { get; set; }
        public bool HasResolution => Resolution != null;

        public bool ResolutionPending => Resolution != null && Status == DisputeStatus.UnderReview;

        public List<DisputeEvidenceViewModel> Evidences { get; set; } = new();
    }

    public class DisputeResolutionViewModel
    {
        public string Decision { get; set; } 
        public decimal GuestRefundAmount { get; set; }
        public decimal HostReleaseAmount { get; set; }
        public decimal DepositCapturedAmount { get; set; }
        public string AdminNotes { get; set; } 
        public DateTime ResolvedAt { get; set; }        
    }

    public class DisputeEvidenceViewModel
    {
        public int Id { get; set; }
        public string FileName { get; set; } 
        public string ContentType { get; set; } 
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }       
    }
}
