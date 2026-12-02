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
            services.AddScoped<IUserAdminService, UserAdminService>();
            services.AddScoped<IVerificationAdminService, VerificationAdminService>();
            services.AddScoped<IAuditLogAdminService, AuditLogAdminService>();
            services.AddScoped<IDashboardService, DashboardService>();

            // ----- M2 (add your services here) -----
            services.AddScoped<IAmenityService, AmenityService>();
            services.AddScoped<ICancellationPolicyService, CancellationPolicyService>();
            services.AddScoped<IPropertyService, PropertyService>();
            services.AddScoped<IPropertiesStatsService, PropertiesStatsService>();

            // ----- M3 (add your services here) -----
            services.AddScoped<IBlockService, BlockService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IListingService, ListingService>();
            services.AddScoped<IBookingsStatsService, BookingsStatsService>();
            services.AddScoped<IBlockManagementService, BlockManagementService>();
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

            // ----- M5 (add your services here) -----

            services.AddScoped<IDisputeRepository, DisputeRepository>();
            services.AddScoped<IDisputeResolutionRepository, DisputeResolutionRepository>();
            services.AddScoped<IUserReviewRepository, UserReviewRepository>();
            services.AddScoped<IListingReviewRepository, ListingReviewRepository>();
            services.AddScoped<IDisputeEvidenceRepository, DisputeEvidenceRepository>();

            services.AddScoped<IDisputeService, DisputeService>();
            services.AddScoped<IResolutionService, ResolutionService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<ITrustStatsService, TrustStatsService>();

            return services;
        }
    }
}