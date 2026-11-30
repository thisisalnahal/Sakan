using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Implementation;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.Services.Implementation;


namespace Sakan.BLL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLogic(this IServiceCollection services)
        {
            // ----- M1 -----
            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<IAuthService, AuthService>();

            // ----- M2 (add your services here) -----
            services.AddScoped<IAmenityService, AmenityService>();
            services.AddScoped<ICancellationPolicyService, CancellationPolicyService>();
            services.AddScoped<IPropertyService, PropertyService>();
            services.AddScoped<IPropertiesStatsService, PropertiesStatsService>();

            // ----- M3 (add your services here) -----
            services.AddScoped<IBlockService, BlockService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IListingService, ListingService>();

            // ----- M4 (add your services here) -----

            // ----- M5 (add your services here) -----

            return services;
        }
    }
}