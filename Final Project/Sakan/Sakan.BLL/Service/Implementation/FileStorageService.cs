using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    // Stub. The real version (saves outside wwwroot) comes on day 2.
    internal class FileStorageService : IFileStorageService
    {
        public (bool Success, string Message, string StorageKey) Save(Stream content, string fileName, string folder)
            => (false, "File storage is not implemented yet.", string.Empty);

        public (bool Success, string Message, Stream? Data) Open(string storageKey)
            => (false, "File storage is not implemented yet.", null);

        public (bool Success, string Message) Delete(string storageKey)
            => (false, "File storage is not implemented yet.");
    }
}