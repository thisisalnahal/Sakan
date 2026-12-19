namespace Sakan.BLL.Service.Abstraction
{
    public interface IGeocodingService
    {
        // Checks that a point picked on the map is inside Egypt. It always checks Egypt's
        // bounding box. When a server key is configured it also asks the Geocoding API.
        // If Google cannot be reached the check passes, so a Google outage never blocks a host.
        (bool Success, string Message) VerifyInEgypt(decimal latitude, decimal longitude);
    }
}
