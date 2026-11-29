using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementation
{
    public class PropertyRepository : IPropertyRepository
    {
        private readonly ApplicationDbContext Db;

        public PropertyRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public (List<Property> Items, int TotalCount) GetPaged(string? governorate, PropertyType? propertyType, bool? isActive, int page, int pageSize)
        {
            var query = Db.Properties
                .AsNoTracking()
                .Include(p => p.Host)
                .Include(p => p.PropertyAddress)
                .Include(p => p.RentalUnits)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(governorate))
                query = query.Where(p => p.PropertyAddress != null && p.PropertyAddress.Governorate == governorate);

            if (propertyType.HasValue)
                query = query.Where(p => p.PropertyType == propertyType.Value);

            if (isActive.HasValue)
                query = query.Where(p => p.IsActive == isActive.Value);

            var total = query.Count();
            var items = query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (items, total);
        }

        public Property? GetDetails(int id)
        {
            return Db.Properties
                .AsNoTracking()
                .AsSplitQuery()
                .Include(p => p.Host)
                .Include(p => p.PropertyAddress)
                .Include(p => p.SharedSpaces)
                .Include(p => p.PropertyAmenities).ThenInclude(pa => pa.Amenity)
                .Include(p => p.RentalUnits).ThenInclude(u => u.UnitAmenities).ThenInclude(ua => ua.Amenity)
                .FirstOrDefault(p => p.Id == id);
        }

        public List<string> GetGovernorates()
        {
            return Db.Set<PropertyAddress>()
                .Where(a => a.Governorate != null)
                .Select(a => a.Governorate!)
                .Distinct()
                .OrderBy(g => g)
                .ToList();
        }

        public int Count(bool? isActive = null)
        {
            return isActive.HasValue
                ? Db.Properties.Count(p => p.IsActive == isActive.Value)
                : Db.Properties.Count();
        }

        public int CountUnits()
        {
            return Db.RentalUnits.Count();
        }

        public (bool HasError, string? Error) SetActive(int id, bool isActive)
        {
            try
            {
                var property = Db.Properties.Find(id);
                if (property == null)
                    return (true, "Property not found.");

                property.IsActive = isActive;
                property.UpdatedAt = DateTime.UtcNow;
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
