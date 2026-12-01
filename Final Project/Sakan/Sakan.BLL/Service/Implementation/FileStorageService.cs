using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class FileStorageService : IFileStorageService
    {
        private const long MaxBytes = 20 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".pdf", ".mp4" };

        private readonly string _uploadsRoot;   // real uploads, outside wwwroot
        private readonly string _seedRoot;      // sample images used by the seeders

        public FileStorageService(IConfiguration config, IHostEnvironment env)
        {
            var configured = config["Storage:RootPath"] ?? "App_Data/uploads";
            var path = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);

            _uploadsRoot = Path.GetFullPath(path);
            _seedRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "wwwroot", "img", "seed"));

            Directory.CreateDirectory(_uploadsRoot);
        }

        public (bool Success, string Message, string StorageKey) Save(Stream content, string fileName, string folder)
        {
            try
            {
                var extension = Path.GetExtension(fileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(extension))
                    return (false, "This file type is not allowed.", string.Empty);

                if (content.CanSeek && content.Length > MaxBytes)
                    return (false, "The file is too large (max 20 MB).", string.Empty);

                var safeFolder = new string(folder.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
                if (safeFolder.Length == 0)
                    safeFolder = "misc";

                var key = safeFolder + "/" + Guid.NewGuid().ToString("N") + extension;
                var fullPath = Resolve(_uploadsRoot, key);
                if (fullPath == null)
                    return (false, "Invalid file location.", string.Empty);

                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                using (var target = File.Create(fullPath))
                {
                    content.CopyTo(target);
                }

                return (true, "File saved.", key);
            }
            catch (Exception ex)
            {
                return (false, "Could not save the file: " + ex.Message, string.Empty);
            }
        }

        public (bool Success, string Message, Stream? Data) Open(string storageKey)
        {
            try
            {
                var fullPath = IsSeedKey(storageKey)
                    ? Resolve(_seedRoot, storageKey.Substring("seed/".Length))
                    : Resolve(_uploadsRoot, storageKey);

                if (fullPath == null || !File.Exists(fullPath))
                    return (false, "File not found.", null);

                var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return (true, "", stream);
            }
            catch (Exception ex)
            {
                return (false, "Could not open the file: " + ex.Message, null);
            }
        }

        public (bool Success, string Message) Delete(string storageKey)
        {
            try
            {
                if (IsSeedKey(storageKey))
                    return (true, "Sample files are not deleted.");

                var fullPath = Resolve(_uploadsRoot, storageKey);
                if (fullPath == null)
                    return (false, "Invalid file location.");

                if (File.Exists(fullPath))
                    File.Delete(fullPath);

                return (true, "File deleted.");
            }
            catch (Exception ex)
            {
                return (false, "Could not delete the file: " + ex.Message);
            }
        }

        private static bool IsSeedKey(string key) => key.StartsWith("seed/", StringComparison.OrdinalIgnoreCase);

        // Returns the full path only when it stays inside the root. Blocks ".." and absolute paths.
        private static string? Resolve(string root, string key)
        {
            var full = Path.GetFullPath(Path.Combine(root, key));
            var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            return full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? full : null;
        }
    }
}