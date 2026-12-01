using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IAmenityRepository
    {
        (List<Amenity> Items, int TotalCount) GetPaged(string? search, bool? isActive, int page, int pageSize);
        Amenity? GetById(int id);
        bool NameExists(string name, int? excludeId = null);
        int Count(bool? isActive = null);

        
        (bool HasError, string? Error) Create(Amenity amenity);
        (bool HasError, string? Error) Update(Amenity amenity);
        (bool HasError, string? Error) SetActive(int id, bool isActive);
    }
}

