using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class GeocodingService : IGeocodingService
    {
        private static readonly HttpClient Client = new()
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        private readonly IOptions<MapOptions> _options;

        public GeocodingService(IOptions<MapOptions> options)
        {
            _options = options;
        }

        public (bool Success, string Message) VerifyInEgypt(decimal latitude, decimal longitude)
        {
            // Rough bounding box of Egypt: a cheap check that needs no network.
            if (latitude < 21.5m || latitude > 31.9m || longitude < 24.5m || longitude > 37.0m)
                return (false, "The location must be inside Egypt.");

            var key = _options.Value.GeoapifyServerKey;
            if (string.IsNullOrWhiteSpace(key))
                return (true, string.Empty);

            try
            {
                var url = "https://api.geoapify.com/v1/geocode/reverse?lat="
                    + latitude.ToString(CultureInfo.InvariantCulture)
                    + "&lon=" + longitude.ToString(CultureInfo.InvariantCulture)
                    + "&format=json&apiKey=" + Uri.EscapeDataString(key);

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = Client.Send(request);

                // Quota, key problems or an outage are our problem, not the host's.
                if (!response.IsSuccessStatusCode)
                    return (true, string.Empty);

                using var stream = response.Content.ReadAsStream();
                using var document = JsonDocument.Parse(stream);

                if (!document.RootElement.TryGetProperty("results", out var results)
                    || results.ValueKind != JsonValueKind.Array)
                    return (true, string.Empty);

                // Much of Egypt is desert with nothing mapped nearby, so "no result" proves
                // nothing and is accepted. Only a result that names another country is refused.
                foreach (var result in results.EnumerateArray())
                {
                    if (!result.TryGetProperty("country_code", out var code))
                        continue;

                    var countryCode = code.GetString();
                    if (string.IsNullOrWhiteSpace(countryCode))
                        continue;

                    return string.Equals(countryCode, "eg", StringComparison.OrdinalIgnoreCase)
                        ? (true, string.Empty)
                        : (false, "The location must be inside Egypt.");
                }

                return (true, string.Empty);
            }
            catch (Exception)
            {
                return (true, string.Empty);
            }
        }
    }
}
