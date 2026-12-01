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

        public static string Format(DateTime? utc)
            => utc.HasValue ? ToCairo(utc.Value).ToString("dd MMM yyyy, HH:mm") : "-";
    }
}