namespace Sakan.BLL.Helper
{
    public static class FileTypeHelper
    {
        public static string GetContentType(string storageKey)
        {
            var extension = Path.GetExtension(storageKey).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".pdf" => "application/pdf",
                ".mp4" => "video/mp4",
                _ => "application/octet-stream"
            };
        }

        public static bool IsImage(string storageKey)
        {
            var extension = Path.GetExtension(storageKey).ToLowerInvariant();
            return extension is ".jpg" or ".jpeg" or ".png";
        }
    }
}