namespace Sakan.BLL.ModelVM
{
    // Everything the map box needs, already resolved by the service: the frame URL is built
    // there, so a view never reads configuration and never sees a coordinate it should not.
    public class MapFrameVM
    {
        // Null when the coordinates are missing or unusable: the view then shows the area text
        // and the link only, never an empty frame.
        public string? Src { get; set; }

        // The iframe title. Read by screen readers and shown when the frame cannot load.
        public string Title { get; set; } = string.Empty;

        // Public area text, repeated under a blocked frame so the box is never blank.
        public string AreaText { get; set; } = string.Empty;

        public string? LinkUrl { get; set; }
        public string LinkText { get; set; } = "View on Google Maps";

        // Optional small print under the link (the "exact address after booking" note).
        public string? Caption { get; set; }

        public bool HasMap => !string.IsNullOrWhiteSpace(Src);
    }
}
