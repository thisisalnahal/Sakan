namespace Sakan.BLL.Options
{
    // Bound from the "Map" section of appsettings / user-secrets.
    // The map is an <iframe> built from a URL template, so switching to the paid Google Maps
    // Embed API later means adding a key here, not editing a view:
    //   EmbedApiKey = "<key>"  ->  KeyedEmbedUrlTemplate is used instead of EmbedUrlTemplate.
    // The default template needs no key and no billing account.
    public sealed class MapOptions
    {
        public const string SectionName = "Map";

        // {lat}, {lng}, {zoom} and {language} are replaced when the frame is built.
        public string EmbedUrlTemplate { get; set; } =
            "https://maps.google.com/maps?q={lat},{lng}&z={zoom}&hl={language}&output=embed";

        // Empty means "use EmbedUrlTemplate". Set a Google Maps Embed API key to switch templates.
        public string EmbedApiKey { get; set; } = string.Empty;

        // Used only when EmbedApiKey is set. {key} is replaced with the (escaped) key.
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
    }
}
