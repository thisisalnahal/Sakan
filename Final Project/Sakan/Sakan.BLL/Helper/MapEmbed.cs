using System.Globalization;
using Sakan.BLL.Options;

namespace Sakan.BLL.Helper
{
    // One place that turns coordinates into the two URLs the location card needs: the embed
    // frame and the "open in Google Maps" link. Nothing here reads configuration directly -
    // the caller passes MapOptions, so a key or template change stays in appsettings.
    public static class MapEmbed
    {
        // 0,0 is the default for an address row that was never given coordinates, so it counts
        // as missing. Anything outside the valid ranges is treated the same way.
        public static bool HasCoordinates(decimal latitude, decimal longitude)
        {
            return latitude != 0m
                && longitude != 0m
                && Math.Abs(latitude) <= 90m
                && Math.Abs(longitude) <= 180m;
        }

        // Rounds a coordinate onto a coarser grid. Used before a booking is confirmed so the
        // exact door is not in the page, not even in the frame URL.
        public static double Soften(double value, int decimals)
        {
            return Math.Round(value, Math.Clamp(decimals, 0, 6), MidpointRounding.AwayFromZero);
        }

        // Radius of the circle drawn around a softened point, so the circle roughly covers the
        // grid cell the real point was rounded into.
        public static int AreaRadiusMeters(int precision)
        {
            return Math.Clamp(precision, 0, 6) switch
            {
                0 => 50000,
                1 => 8000,
                2 => 800,
                _ => 150
            };
        }

        // Null when the coordinates are unusable, so the caller renders the area text and the
        // link instead of an empty frame.
        public static string? EmbedSrc(double latitude, double longitude, int zoom, MapOptions options)
        {
            if (!HasCoordinates((decimal)latitude, (decimal)longitude))
                return null;

            var key = options.EmbedApiKey;
            var keyed = !string.IsNullOrWhiteSpace(key);
            var template = keyed ? options.KeyedEmbedUrlTemplate : options.EmbedUrlTemplate;
            if (string.IsNullOrWhiteSpace(template))
                return null;

            return template
                .Replace("{lat}", Number(latitude), StringComparison.Ordinal)
                .Replace("{lng}", Number(longitude), StringComparison.Ordinal)
                .Replace("{zoom}", Math.Clamp(zoom, 1, 21).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{language}", Uri.EscapeDataString(options.Language ?? "en"), StringComparison.Ordinal)
                .Replace("{key}", Uri.EscapeDataString(key ?? string.Empty), StringComparison.Ordinal);
        }

        // A point on the map, for the "open in Google Maps" link.
        public static string OpenUrl(double latitude, double longitude)
        {
            return "https://www.google.com/maps/search/?api=1&query="
                + Number(latitude) + "," + Number(longitude);
        }

        // A text search, for the area-only link a guest sees before booking.
        public static string OpenUrl(string query)
        {
            return "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(query ?? string.Empty);
        }

        private static string Number(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }
    }
}
