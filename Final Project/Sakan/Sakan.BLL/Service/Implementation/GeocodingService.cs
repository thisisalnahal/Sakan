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

            var key = _options.Value.ServerApiKey;
            if (string.IsNullOrWhiteSpace(key))
                return (true, string.Empty);

            try
            {
                var url = "https://maps.googleapis.com/maps/api/geocode/json?latlng="
                    + latitude.ToString(CultureInfo.InvariantCulture) + ","
                    + longitude.ToString(CultureInfo.InvariantCulture)
                    + "&result_type=country&key=" + Uri.EscapeDataString(key);

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = Client.Send(request);
                if (!response.IsSuccessStatusCode)
                    return (true, string.Empty);

                using var stream = response.Content.ReadAsStream();
                using var document = JsonDocument.Parse(stream);
                var root = document.RootElement;

                var status = root.TryGetProperty("status", out var statusElement) ? statusElement.GetString() : null;
                if (status == "ZERO_RESULTS")
                    return (false, "That point is not on land in Egypt. Move the pin.");

                // Any other non-OK status (quota, key restriction, ...) is our problem, not the host's.
                if (status != "OK" || !root.TryGetProperty("results", out var results))
                    return (true, string.Empty);

                foreach (var result in results.EnumerateArray())
                {
                    if (!result.TryGetProperty("address_components", out var components))
                        continue;

                    foreach (var component in components.EnumerateArray())
                    {
                        if (component.TryGetProperty("short_name", out var shortName)
                            && shortName.GetString() == "EG")
                            return (true, string.Empty);
                    }
                }

                return (false, "The location must be inside Egypt.");
            }
            catch (Exception)
            {
                return (true, string.Empty);
            }
        }
    }
}
