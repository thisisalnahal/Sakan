namespace Sakan.BLL.Helper
{
    public static class UploadRules
    {
        public const long MaxImageBytes = 5 * 1024 * 1024;
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png" };

        // Returns an error message, or null when the image is fine.
        public static string? CheckImage(string fileName, long length)
        {
            if (length <= 0)
                return "The file is empty.";

            if (length > MaxImageBytes)
                return "The image is too large (max 5 MB).";

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!ImageExtensions.Contains(extension))
                return "Only JPG and PNG images are allowed.";

            return null;
        }
    }
}