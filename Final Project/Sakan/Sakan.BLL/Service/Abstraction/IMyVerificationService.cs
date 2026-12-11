using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IMyVerificationService
    {
        (bool Success, string Message, MyVerificationVM Data) GetStatus(string userId);

        (bool Success, string Message) Submit(string userId, string documentType,
            Stream front, string frontName, long frontLength,
            Stream? back, string? backName, long backLength);

        (bool Success, string Message, string StorageKey) GetDocumentKey(string userId, int id, string side);
    }
}