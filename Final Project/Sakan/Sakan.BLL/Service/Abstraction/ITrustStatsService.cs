using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface ITrustStatsService
    {
        List<StatItem> GetStats();
    }
}
