namespace Sakan.BLL.Service.Abstraction
{
    public interface IFileStorageService
    {
        // folder examples: identity, listings, evidence. Returns the storage key to save in the database.
        (bool Success, string Message, string StorageKey) Save(Stream content, string fileName, string folder);
        (bool Success, string Message, Stream? Data) Open(string storageKey);
        (bool Success, string Message) Delete(string storageKey);
    }
}