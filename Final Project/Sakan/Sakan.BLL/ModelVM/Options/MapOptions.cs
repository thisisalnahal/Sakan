namespace Sakan.BLL.Options
{
    // Bound from the "Map" section of appsettings / user-secrets / environment variables.
    // Keys never go in appsettings.json in the repository. Use user-secrets while developing
    //   dotnet user-secrets set "Map:GeoapifyApiKey" "<key>" --project Sakan.PL
    // and environment variables in production (Map__GeoapifyApiKey, Map__GeoapifyServerKey).
    public sealed class MapOptions
    {
        public const string SectionName = "Map";

        // Geoapify key used in the browser: map tiles, address search on the host form and the
        // location card the guest sees. It is visible in the page, so restrict it in the
        // Geoapify dashboard (allowed origins) and keep it separate from the server key.
        // Empty means the host form falls back to pasting a Google Maps link and the guest
        // card falls back to the plain embedded frame below.
        public string GeoapifyApiKey { get; set; } = string.Empty;

        // Geoapify key used only by the server, to check a picked location. Never sent to a
        // browser. Empty means the server only checks Egypt's bounding box.
        public string GeoapifyServerKey { get; set; } = string.Empty;

        // Geoapify raster style used for the map tiles.
        public string TileStyle { get; set; } = "osm-bright";

        // {lat}, {lng}, {zoom} and {language} are replaced when the frame is built.
        // Used only while no Geoapify key is configured. This URL is not part of Google's
        // documented APIs, so treat it as a stopgap.
        public string EmbedUrlTemplate { get; set; } =
            "https://maps.google.com/maps?q={lat},{lng}&z={zoom}&hl={language}&output=embed";

        // Optional Google Maps Embed API key. A Google key needs a billing account; empty means
        // EmbedUrlTemplate is used.
        public string EmbedApiKey { get; set; } = string.Empty;

        // Used when EmbedApiKey is set. {key} is replaced with the (escaped) key.
        public string KeyedEmbedUrlTemplate { get; set; } =
            "https://www.google.com/maps/embed/v1/place?key={key}&q={lat},{lng}&zoom={zoom}&language={language}";

        // Before a booking is confirmed: the point is rounded to this many decimals
        // (2 decimals is about 1 km) and shown at AreaZoom, so the door is not on the page.
        public int AreaPrecision { get; set; } = 2;

        // Neighbourhood view before a booking, street view of the building after it.
        public int AreaZoom { get; set; } = 14;
        public int ExactZoom { get; set; } = 17;

        // Language of the map labels and of the address search results.
        public string Language { get; set; } = "en";

        public bool HasInteractiveMap => !string.IsNullOrWhiteSpace(GeoapifyApiKey);
    }
}
