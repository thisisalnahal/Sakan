using Sakan.BLL.ModelVM.Accounts;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IProfileService
    {
        Task<(bool Success, string Message, ProfileVM? Data)> GetMine(string userId);
        (bool Success, string Message, EditProfileVM? Data) GetForEdit(string userId);
        Task<(bool Success, string Message)> Update(string userId, EditProfileVM vm);

        (bool Success, string Message) SetPhoto(string userId, Stream content, string fileName, long length);
        (bool Success, string Message) RemovePhoto(string userId);

        // Used by the public photo action. Success = false when the user has no photo.
        (bool Success, string Message, string StorageKey) GetPhotoKey(string userId);

    }
}