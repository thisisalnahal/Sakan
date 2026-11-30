using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Implementation;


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