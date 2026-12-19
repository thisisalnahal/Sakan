using System.Globalization;
using System.Text.RegularExpressions;

namespace Sakan.BLL.Helper
{
    public static class MapLinkParser
    {
        private static readonly HttpClient Client = new(new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5
        })
        {
            Timeout = TimeSpan.FromSeconds(8)
        };

        private static readonly Regex[] Patterns =
        {
            new(@"!3d(-?\d+(?:\.\d+)?)!4d(-?\d+(?:\.\d+)?)", RegexOptions.Compiled),
            new(@"@(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)", RegexOptions.Compiled),
            new(@"[?&](?:q|ll|query|destination)=(-?\d+(?:\.\d+)?)(?:,|%2C)[+\s]*(-?\d+(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            // Path form used by shared links: /maps/search/29.99,+31.16/ and /maps/place/29.99,31.16/
            new(@"/maps/(?:search|place|dir)/(-?\d+(?:\.\d+)?),[+\s]*(-?\d+(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new(@"^\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled)
        };

        public static (bool Success, string Message, decimal Latitude, decimal Longitude) Parse(string? link)
        {
            if (string.IsNullOrWhiteSpace(link))
                return (false, "Paste a Google Maps link.", 0m, 0m);

            var text = link.Trim();

            var direct = Extract(text);
            if (direct.Success)
                return direct;

            if (Uri.TryCreate(text, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps
                && (uri.Host == "maps.app.goo.gl" || uri.Host == "goo.gl"))
            {
                try
                {
                    using var response = Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead)
                        .GetAwaiter().GetResult();
                    var finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? string.Empty;
                    var resolved = Extract(Uri.UnescapeDataString(finalUrl));
                    if (resolved.Success)
                        return resolved;
                }
                catch (Exception)
                {
                    return (false, "Could not open the map link. Check it and try again.", 0m, 0m);
                }
            }

            return (false, "This does not look like a Google Maps location link.", 0m, 0m);
        }

        private static (bool Success, string Message, decimal Latitude, decimal Longitude) Extract(string text)
        {
            foreach (var pattern in Patterns)
            {
                var match = pattern.Match(text);
                if (!match.Success)
                    continue;

                if (!decimal.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                    || !decimal.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                    continue;

                if (lat < -90m || lat > 90m || lng < -180m || lng > 180m)
                    continue;

                return (true, "", Math.Round(lat, 6), Math.Round(lng, 6));
            }

            return (false, "", 0m, 0m);
        }
    }
}