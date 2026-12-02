
using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    // Dashboard cards for M2 (contract from the plan, section 5)
    public interface IPropertiesStatsService
    {
        List<StatItem> GetStats();
    }
}

