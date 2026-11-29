using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion 
{
    public class AmenityRepository : IAmenityRepository
    {
        private readonly ApplicationDbContext Db;

        public AmenityRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public (List<Amenity> Items, int TotalCount) GetPaged(string? search, bool? isActive, int page, int pageSize)
        {
            var query = Db.Amenities.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(a => a.Name.Contains(s));
            }

            if (isActive.HasValue)
            {
                query = query.Where(a => a.IsActive == isActive.Value);
            }

            var total = query.Count();
            var items = query
                .OrderBy(a => a.Category)
                .ThenBy(a => a.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (items, total);
        }

        public Amenity? GetById(int id)
        {
            return Db.Amenities.FirstOrDefault(a => a.Id == id);
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            return Db.Amenities.Any(a => a.Name == name && (excludeId == null || a.Id != excludeId));
        }

        public int Count(bool? isActive = null)
        {
            return isActive.HasValue
                ? Db.Amenities.Count(a => a.IsActive == isActive.Value)
                : Db.Amenities.Count();
        }

        public (bool HasError, string? Error) Create(Amenity amenity)
        {
            try
            {
                Db.Amenities.Add(amenity);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) Update(Amenity amenity)
        {
            try
            {
                Db.Amenities.Update(amenity);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SetActive(int id, bool isActive)
        {
            try
            {
                var amenity = Db.Amenities.Find(id);
                if (amenity == null)
                    return (true, "Amenity not found.");

                amenity.IsActive = isActive;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}
