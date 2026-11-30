using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBookingsStatsService
    {
        // Dashboard cards for M3 (bookings and listings)
        List<StatItem> GetStats();
    }
}