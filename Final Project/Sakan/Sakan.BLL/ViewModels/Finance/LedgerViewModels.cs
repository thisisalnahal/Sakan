using Sakan.BLL.ModelVM;

namespace Sakan.BLL.ViewModels.Finance;

public class TransactionRowVM
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public int? DisputeResolutionId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class LedgerIndexVM
{
    public List<TransactionRowVM> Items { get; set; } = new();
    public PagingInfo Paging { get; set; } = new();
    public string? Type { get; set; }
    public string? Status { get; set; }
    public int? BookingId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class LedgerBalanceVM
{
    public int BookingId { get; set; }
    public string Currency { get; set; } = "EGP";
    public decimal Captured { get; set; }
    public decimal Refunded { get; set; }
    public decimal ReleasedToHost { get; set; }      // Paid rental payouts: net + platform fee + penalty deduction
    public decimal HeldByPlatform { get; set; }      // rental payouts not yet paid
    public decimal Accounted { get; set; }           // Refunded + ReleasedToHost + HeldByPlatform
    public decimal Difference { get; set; }          // Captured - Accounted
    public decimal DepositCapturedLedger { get; set; }
    public decimal DepositCapturedCached { get; set; }
    public bool DepositBalanced { get; set; }
    public bool IsBalanced { get; set; }
}

public class LedgerBookingVM
{
    public int BookingId { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string Currency { get; set; } = "EGP";
    public decimal RentalAmount { get; set; }
    public decimal SecurityDepositAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal CommissionRate { get; set; }

    public string? AuthorizationStatus { get; set; }
    public decimal? AuthorizationAmount { get; set; }

    public string? DepositStatus { get; set; }
    public decimal? DepositAmount { get; set; }
    public decimal? DepositCaptured { get; set; }

    public LedgerBalanceVM Balance { get; set; } = new();
    public List<TransactionRowVM> Transactions { get; set; } = new();
    public List<PayoutRowVM> Payouts { get; set; } = new();
}
