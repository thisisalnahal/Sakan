namespace Sakan.BLL.Options
{
    public sealed class PlatformOptions
    {
        public const string SectionName = "Platform";

        public decimal CommissionRate { get; set; } = 0.10m;
        public int PendingApprovalHours { get; set; } = 24;
        public int IssueWindowHours { get; set; } = 24;
        public int DamageWindowHours { get; set; } = 48;
        public int MaintenanceIntervalSeconds { get; set; } = 60;
        public List<HostPenaltyTierOptions> HostPenaltyTiers { get; set; } =
        [
            new() { MinHoursBeforeCheckIn = 336, PenaltyRate = 0.10m },
            new() { MinHoursBeforeCheckIn = 48, PenaltyRate = 0.25m },
            new() { MinHoursBeforeCheckIn = 0, PenaltyRate = 0.50m }
        ];
    }

    public sealed class HostPenaltyTierOptions
    {
        public int MinHoursBeforeCheckIn { get; set; }
        public decimal PenaltyRate { get; set; }
    }
}
