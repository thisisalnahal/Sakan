namespace Sakan.BLL.ModelVM.Finance;

public class HostEarningsVM
{
    public string Currency { get; set; } = "EGP";
    public decimal UpcomingNet { get; set; }
    public decimal PaidTotal { get; set; }
    public decimal OpenPenaltiesTotal { get; set; }
    public decimal ThisMonthPaid { get; set; }
    public List<PayoutRowVM> Payouts { get; set; } = new();
}

public class PaymentRowVM
{
    public DateTime CreatedAtUtc { get; set; }
    public string Label { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;   // shown to Admin only
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Status { get; set; } = string.Empty;
}

public class BookingPaymentsVM
{
    public int BookingId { get; set; }
    public bool IsAdmin { get; set; }
    public List<PaymentRowVM> Rows { get; set; } = new();
}
