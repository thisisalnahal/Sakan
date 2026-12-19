using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    public class PropertyRepository : IPropertyRepository
    {
        private readonly ApplicationDbContext _db;

        public PropertyRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        // MODIFIED signature
        public (List<Property> Items, int TotalCount) GetPaged(string? governorate, PropertyType? propertyType, bool? isActive, int page, int pageSize, PropertyApprovalStatus? approvalStatus = null)
        {
            var query = _db.Properties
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

            // NEW: add after the isActive filter
            if (approvalStatus.HasValue)
                query = query.Where(p => p.ApprovalStatus == approvalStatus.Value);

            var total = query.Count();
            // MODIFIED ordering: pending properties first so the admin sees them at the top, then newest
            var items = query
                .OrderBy(p => p.ApprovalStatus == PropertyApprovalStatus.Pending ? 0 : 1) // NEW
                .ThenByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (items, total);
        }

        public Property? GetDetails(int id)
        {
            return _db.Properties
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
            return _db.Set<PropertyAddress>()
                .Where(a => a.Governorate != null)
                .Select(a => a.Governorate!)
                .Distinct()
                .OrderBy(g => g)
                .ToList();
        }

        // The governorate filter on Explore only offers places a guest can actually reach:
        // an active property an admin has approved. GetGovernorates above stays unfiltered
        // because the admin and host property lists also need governorates that only have
        // pending or inactive properties.
        public List<string> GetExploreGovernorates()
        {
            return _db.Set<PropertyAddress>()
                .Where(a => a.Governorate != null
                            && a.Property.IsActive
                            && a.Property.ApprovalStatus == PropertyApprovalStatus.Approved)
                .Select(a => a.Governorate!)
                .Distinct()
                .OrderBy(g => g)
                .ToList();
        }

        public int Count(bool? isActive = null)
        {
            return isActive.HasValue
                ? _db.Properties.Count(p => p.IsActive == isActive.Value)
                : _db.Properties.Count();
        }

        public int CountUnits()
        {
            return _db.RentalUnits.Count();
        }

        public PropertyAddress? GetAddress(int propertyId)
        {
            return _db.Set<PropertyAddress>()
            .AsNoTracking()
            .FirstOrDefault(a => a.PropertyId == propertyId);
        }

        public (bool HasError, string? Error) SetActive(int id, bool isActive)
        {
            try
            {
                var property = _db.Properties.Find(id);
                if (property == null)
                    return (true, "Property not found.");

                property.IsActive = isActive;
                property.UpdatedAt = DateTime.UtcNow;
                _db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        // NEW: add next to SetActive
        public (bool HasError, string? Error) SetApprovalStatus(int id, PropertyApprovalStatus status)
        {
            try
            {
                var property = _db.Properties.Find(id);
                if (property == null)
                    return (true, "Property not found.");

                property.ApprovalStatus = status;
                property.UpdatedAt = DateTime.UtcNow;
                _db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}