using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IVerificationAdminService
    {
        (bool Success, string Message, GetAllVerificationsVM Data) GetAll(string? status, int page);
        (bool Success, string Message, GetVerificationVM? Data) GetById(int id);
        (bool Success, string Message, string StorageKey) GetDocumentKey(int id, string side);
        (bool Success, string Message) Approve(int id, string adminId);
        (bool Success, string Message) Reject(RejectVerificationVM vm, string adminId);
    }
}
