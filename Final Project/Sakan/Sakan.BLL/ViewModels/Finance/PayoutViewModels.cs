using Sakan.BLL.ModelVM;

namespace Sakan.BLL.ViewModels.Finance;

public class PayoutRowVM
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string HostId { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
    public string HostEmail { get; set; } = string.Empty;
    public string PayoutType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal PenaltyDeductionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string Currency { get; set; } = "EGP";
    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
}

public class PayoutIndexVM
{
    public List<PayoutRowVM> Items { get; set; } = new();
    public PagingInfo Paging { get; set; } = new();
    public string? Status { get; set; }
    public string? Type { get; set; }
    public string? HostQuery { get; set; }
}

public class PayoutDeductionVM
{
    public int PenaltyId { get; set; }
    public decimal Amount { get; set; }
}

public class PayoutDetailsVM
{
    public PayoutRowVM Payout { get; set; } = new();
    public List<TransactionRowVM> Transactions { get; set; } = new();
    public List<PayoutDeductionVM> Deductions { get; set; } = new();
    public bool CanRelease { get; set; }
    public string? ReleaseBlockedReason { get; set; }
}