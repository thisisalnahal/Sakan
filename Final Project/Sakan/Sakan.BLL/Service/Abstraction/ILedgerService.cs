using Sakan.BLL.ViewModels.Finance;

namespace Sakan.BLL.Service.Abstraction
{
    public interface ILedgerService
    {
        Task<LedgerIndexVM> GetIndexAsync(string? type, string? status, int? bookingId, DateTime? from, DateTime? to, int page);
        Task<LedgerBookingVM?> GetBookingLedgerAsync(int bookingId);
    }
}