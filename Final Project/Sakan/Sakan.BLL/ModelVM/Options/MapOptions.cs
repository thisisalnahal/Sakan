namespace Sakan.BLL.Options
{
    // Bound from the "Map" section of appsettings / user-secrets / environment variables.
    // Keys never go in appsettings.json in the repository. Use user-secrets while developing
    //   dotnet user-secrets set "Map:BrowserApiKey" "<key>" --project Sakan.PL
    // and environment variables in production (Map__BrowserApiKey, Map__ServerApiKey).
    public sealed class MapOptions
    {
        public const string SectionName = "Map";

        // Key used in the browser: the Maps JavaScript API (map and address search on the host
        // form) and the Maps Embed API (the map the guest sees). Restrict it in Google Cloud to
        // your site's HTTP referrers and to those APIs plus Places API (New).
        // Empty means the host form falls back to pasting a Google Maps link.
        public string BrowserApiKey { get; set; } = string.Empty;

        // Key used only by the server to check a picked location with the Geocoding API.
        // Restrict it to the server's IP address and to the Geocoding API. Empty means the
        // server only checks that the point is inside Egypt's bounding box.
        public string ServerApiKey { get; set; } = string.Empty;

        // Map ID of the host form map (needed for the pin). DEMO_MAP_ID is for development only:
        // create a real Map ID in Google Cloud for production.
        public string MapId { get; set; } = "DEMO_MAP_ID";

        // {lat}, {lng}, {zoom} and {language} are replaced when the frame is built.
        // Used only while no key is configured. This URL is not part of Google's documented APIs.
        public string EmbedUrlTemplate { get; set; } =
            "https://maps.google.com/maps?q={lat},{lng}&z={zoom}&hl={language}&output=embed";

        // Optional separate key for the Embed API. Empty means BrowserApiKey is used.
        public string EmbedApiKey { get; set; } = string.Empty;

        // Used when a key is available. {key} is replaced with the (escaped) key.
        public string KeyedEmbedUrlTemplate { get; set; } =
            "https://www.google.com/maps/embed/v1/place?key={key}&q={lat},{lng}&zoom={zoom}&language={language}";

        // Before a booking is confirmed: the point is rounded to this many decimals
        // (2 decimals is about 1 km) and shown at AreaZoom, so the door is not on the page.
        public int AreaPrecision { get; set; } = 2;

        // Neighbourhood view before a booking, street view of the building after it.
        public int AreaZoom { get; set; } = 14;
        public int ExactZoom { get; set; } = 17;

        // Passed to Google as hl= (and language= on the Embed API template).
        public string Language { get; set; } = "en";

        // The key the Embed API frame uses: the dedicated one, else the browser key.
        public string EffectiveEmbedKey =>
            !string.IsNullOrWhiteSpace(EmbedApiKey) ? EmbedApiKey : BrowserApiKey;
    }
}
