using Sakan.BLL.ViewModels.Finance;
using Sakan.DAL.Entities;

namespace Sakan.BLL.Service.Implementation
{
    internal static class FinanceHelpers
    {
        private static readonly TimeZoneInfo Cairo = FindCairo();

        private static TimeZoneInfo FindCairo()
        {
            foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return TimeZoneInfo.Utc;
        }

        public static int NormalizePage(int page) => page < 1 ? 1 : page;

        public static T? ParseEnum<T>(string? value) where T : struct, Enum =>
            Enum.TryParse<T>(value, true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;

        // A date typed by the admin is a Cairo date; the DB stores UTC.
        public static DateTime? CairoStartToUtc(DateTime? date) =>
            date is null ? null : CairoToUtc(date.Value.Date);

        public static DateTime? CairoEndToUtc(DateTime? date) =>
            date is null ? null : CairoToUtc(date.Value.Date.AddDays(1));

        private static DateTime CairoToUtc(DateTime local)
        {
            var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            if (Cairo.IsInvalidTime(unspecified)) unspecified = unspecified.AddHours(1);
            return TimeZoneInfo.ConvertTimeToUtc(unspecified, Cairo);
        }

        public static decimal Round(decimal value) =>
            Math.Round(value, 2, MidpointRounding.AwayFromZero);

        public static TransactionRowVM ToRow(FinancialTransaction t) => new()
        {
            Id = t.Id,
            BookingId = t.BookingId,
            TransactionType = t.TransactionType.ToString(),
            Amount = t.Amount,
            Currency = t.Currency,
            Status = t.Status.ToString(),
            Reason = t.Reason,
            DisputeResolutionId = t.DisputeResolutionId,
            CreatedAtUtc = t.CreatedAt
        };

        public static PayoutRowVM ToRow(HostPayout p) => new()
        {
            Id = p.Id,
            BookingId = p.BookingId,
            HostId = p.HostId,
            HostName = p.Host?.FullName ?? string.Empty,
            HostEmail = p.Host?.Email ?? string.Empty,
            PayoutType = p.PayoutType.ToString(),
            Status = p.Status.ToString(),
            GrossAmount = p.GrossAmount,
            CommissionAmount = p.CommissionAmount,
            PenaltyDeductionAmount = p.PenaltyDeductionAmount,
            NetAmount = p.NetAmount,
            Currency = p.Currency,
            ScheduledAtUtc = p.ScheduledAt,
            PaidAtUtc = p.PaidAt
        };
    }
}