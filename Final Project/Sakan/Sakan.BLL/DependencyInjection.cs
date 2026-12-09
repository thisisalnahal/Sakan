using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Implementation;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.Services.Implementation;
using Sakan.DAL.Repositories.Abstraction;
using Sakan.DAL.Repositories.Implementaion;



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

            services.AddScoped<IFinancialTransactionRepository, FinancialTransactionRepository>();
            services.AddScoped<IPaymentAuthorizationRepository, PaymentAuthorizationRepository>();
            services.AddScoped<ISecurityDepositRepository, SecurityDepositRepository>();
            services.AddScoped<IHostPayoutRepository, HostPayoutRepository>();
            services.AddScoped<IHostPenaltyRepository, HostPenaltyRepository>();
            services.AddScoped<IHostPenaltyDeductionRepository, HostPenaltyDeductionRepository>();
            services.AddScoped<IDisputeResolutionReadRepository, DisputeResolutionReadRepository>();

            services.AddScoped<ILedgerService, LedgerService>();
            services.AddScoped<ILedgerBalanceService, LedgerBalanceService>();
            services.AddScoped<IPayoutService, PayoutService>();
            services.AddScoped<IPenaltyService, PenaltyService>();
            services.AddScoped<IDepositService, DepositService>();
            services.AddScoped<IResolutionFinanceService, ResolutionFinanceService>();
            services.AddScoped<IFinanceStatsService, FinanceStatsService>();

            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IHostPenaltyService, HostPenaltyService>();
            services.AddScoped<IHostEarningsService, HostEarningsService>();
            services.AddScoped<IBookingPaymentsService, BookingPaymentsService>();

                    // The hosted service resolves each task by its concrete type, so register both
            services.AddScoped<ReleasePayoutsTask>();
            services.AddScoped<IMaintenanceTask, ReleasePayoutsTask>();
            services.AddScoped<ReleaseDepositsTask>();
            services.AddScoped<IMaintenanceTask, ReleaseDepositsTask>();

            // ----- M5 (add your services here) -----

            return services;
        }
    }
}