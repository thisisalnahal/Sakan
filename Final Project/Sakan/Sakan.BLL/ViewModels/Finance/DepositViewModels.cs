using Sakan.BLL.ModelVM;
using Sakan.BLL.Services.Abstraction;

namespace Sakan.BLL.ViewModels.Finance;

public class DepositRowVM
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public decimal CapturedAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AuthorizedAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
    public bool CanRelease { get; set; }
    public string? BlockedReason { get; set; }
}

public class DepositIndexVM
{
    public List<DepositRowVM> Items { get; set; } = new();
    public PagingInfo Paging { get; set; } = new();
    public string? Status { get; set; }
}