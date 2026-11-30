using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Services.Abstraction
{
    public interface IFinanceStatsService
    {
        List<StatItem> GetStats();
    }
}