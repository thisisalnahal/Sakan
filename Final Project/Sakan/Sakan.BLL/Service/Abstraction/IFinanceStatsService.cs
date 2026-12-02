using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IFinanceStatsService
    {
        List<StatItem> GetStats();
    }
}