
using Sakan.BLL.Helper;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation 
{
    public class ListingImageService : IListingImageService 
    {
        private readonly IExploreRepository _repo;
        private readonly IFileStorageService _storage;

        public ListingImageService(IExploreRepository repo, IFileStorageService storage)
        {
            _repo = repo;
            _storage = storage;
        }

        public (bool Success, string Message, Stream? Data, string ContentType, bool IsPublic) Open(int imageId, string? userId, bool isAdmin)
        {
            try
            {
                var info = _repo.GetImageAccess(imageId);
                if (info == null)
                    return (false, "Image not found.", null, string.Empty, false);

                var isOwner = !string.IsNullOrEmpty(userId) && info.HostId == userId;

                
                if (!info.IsPublished && !isOwner && !isAdmin)
                    return (false, "Image not found.", null, string.Empty, false);

                var file = _storage.Open(info.StorageKey);
                if (!file.Success || file.Data == null)
                    return (false, file.Message, null, string.Empty, false);

                return (true, string.Empty, file.Data, FileTypeHelper.GetContentType(info.StorageKey), info.IsPublished);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null, string.Empty, false);
            }
        }
    }
}

