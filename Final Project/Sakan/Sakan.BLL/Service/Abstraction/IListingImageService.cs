
namespace Sakan.BLL.Service.Abstraction
{
    public interface IListingImageService
    {
        
        
        (bool Success, string Message, Stream? Data, string ContentType, bool IsPublic) Open(int imageld, string? userId, bool isAdmin);
    } 
}

