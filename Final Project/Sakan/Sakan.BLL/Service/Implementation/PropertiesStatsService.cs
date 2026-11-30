using Sakan.BLL.ModelVM;
using Sakan.BLL.Services.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Services.Implementation
{
    public class PropertiesStatsService : IPropertiesStatsService
    {
        private readonly IPropertyRepository _properties;
        private readonly IAmenityRepository _amenities;
        private readonly ICancellationPolicyRepository _policies;

        public PropertiesStatsService(
            IPropertyRepository properties,
            IAmenityRepository amenities,
            ICancellationPolicyRepository policies)
        {
            _properties = properties;
            _amenities = amenities;
            _policies = policies;
        }

        public List<StatItem> GetStats()
        {
            return new List<StatItem>
            {
                new StatItem { Label = "Properties", Value = _properties.Count().ToString("N0"), Url = "/AdminProperties" },
                new StatItem { Label = "Rental units", Value = _properties.CountUnits().ToString("N0"), Url = "/AdminProperties" },
                new StatItem { Label = "Active amenities", Value = _amenities.Count(true).ToString("N0"), Url = "/AdminAmenities" },
                new StatItem { Label = "Active cancellation policies", Value = _policies.Count(true).ToString("N0"), Url = "/AdminPolicies" }
            };
        }
    }
}
