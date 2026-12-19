namespace Sakan.BLL.ModelVM
{
    // Everything the map box needs, already resolved by the service: the frame URL and the point
    // are built there, so a view never reads configuration and never sees a coordinate it
    // should not.
    public class MapFrameVM
    {
        // Null when the coordinates are missing or unusable: the view then shows the area text
        // and the link only, never an empty frame.
        public string? Src { get; set; }

        // The point to draw when the interactive (Geoapify) map is available. Before a booking
        // this is the softened point, never the door.
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public int Zoom { get; set; } = 14;

        // True before a booking is confirmed: a circle is drawn around the point instead of a pin.
        public bool IsApproximate { get; set; }
        public int AreaRadiusMeters { get; set; } = 800;

        // The map title. Read by screen readers and shown when the map cannot load.
        public string Title { get; set; } = string.Empty;

        // Public area text, repeated under a blocked map so the box is never blank.
        public string AreaText { get; set; } = string.Empty;

        public string? LinkUrl { get; set; }
        public string LinkText { get; set; } = "View on Google Maps";

        // Optional small print under the link (the "exact address after booking" note).
        public string? Caption { get; set; }

        public bool HasPoint => Latitude.HasValue && Longitude.HasValue;
        public bool HasMap => !string.IsNullOrWhiteSpace(Src);
    }
}
