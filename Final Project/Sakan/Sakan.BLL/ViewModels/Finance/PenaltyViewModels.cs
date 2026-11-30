using Sakan.BLL.ModelVM;

namespace Sakan.BLL.ViewModels.Finance;

public class PenaltyRowVM
{
    public int Id { get; set; }
    public string HostName { get; set; } = string.Empty;
    public string HostEmail { get; set; } = string.Empty;
    public int CancelledBookingId { get; set; }
    public decimal Amount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public int DeductionsCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool CanWaive { get; set; }
}

public class PenaltyIndexVM
{
    public List<PenaltyRowVM> Items { get; set; } = new();
    public PagingInfo Paging { get; set; } = new();
    public string? Status { get; set; }
    public string? HostQuery { get; set; }
}