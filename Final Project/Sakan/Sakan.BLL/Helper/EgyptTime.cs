namespace Sakan.BLL.Helper
{
    public static class EgyptTime
    {
        private static readonly TimeZoneInfo Zone = GetZone();

        private static TimeZoneInfo GetZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
            }
        }

        // The database stores UTC. Use these only when displaying a date.
        public static DateTime ToCairo(this DateTime utc)
            => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        // Used by the date filters: the admin picks a Cairo date, the database stores UTC.
        public static DateTime ToUtc(DateTime cairoLocal)
        {
            var local = DateTime.SpecifyKind(cairoLocal, DateTimeKind.Unspecified);
            if (Zone.IsInvalidTime(local))
                local = local.AddHours(1);

            return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
        }

        public static string Format(DateTime? utc)
            => utc.HasValue ? ToCairo(utc.Value).ToString("dd MMM yyyy, HH:mm") : "-";
    }
}