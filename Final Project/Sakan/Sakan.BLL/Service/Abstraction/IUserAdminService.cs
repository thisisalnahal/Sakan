using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IUserAdminService
    {
        Task<(bool Success, string Message, GetAllUsersVM Data)> GetAll(string? term, bool? isActive, int page);
        Task<(bool Success, string Message, GetUserVM? Data)> GetById(string id);
        Task<(bool Success, string Message)> SetActive(string id, bool isActive, string adminId);
        Task<(bool Success, string Message)> AddRole(string id, string role, string adminId);
        Task<(bool Success, string Message)> RemoveRole(string id, string role, string adminId);
    }
}
