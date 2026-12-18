using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class AvailabilityBlockRepository : IAvailabilityBlockRepository
    {
        private readonly ApplicationDbContext _db;

        public AvailabilityBlockRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (bool Success, string Message, AvailabilityBlock? Data) GetByDisputeResolutionId(int disputeResolutionId)
        {
            try
            {
                var block = _db.Set<AvailabilityBlock>()
                    .AsNoTracking()
                    .FirstOrDefault(b => b.DisputeResolutionId == disputeResolutionId);

                if (block == null)
                    return (false, "Block not found.", null);

                return (true, "", block);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, AvailabilityBlock? Data) GetById(int id)
        {
            try
            {
                var block = _db.Set<AvailabilityBlock>()
                    .AsNoTracking()
                    .FirstOrDefault(b => b.Id == id);

                if (block == null)
                    return (false, "Block not found.", null);

                return (true, "", block);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, List<AvailabilityBlock> Data, int TotalCount) Search(
            int? rentalUnitId, BlockType? blockType, int page, int pageSize)
        {
            try
            {
                var query = _db.Set<AvailabilityBlock>()
                    .AsNoTracking()
                    .Include(b => b.RentalUnit)
                    .AsQueryable();

                if (rentalUnitId.HasValue)
                    query = query.Where(b => b.RentalUnitId == rentalUnitId.Value);

                if (blockType.HasValue)
                    query = query.Where(b => b.BlockType == blockType.Value);

                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                var total = query.Count();
                var list = query
                    .OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .ToList();

                return (true, "", list, total);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<AvailabilityBlock>(), 0);
            }
        }

        public (bool Success, string Message, bool Data) HasOverlap(int rentalUnitId, DateTime startUtc, DateTime endUtc)
        {
            try
            {
                var overlap = _db.Set<AvailabilityBlock>()
                    .AsNoTracking()
                    .Any(b => b.RentalUnitId == rentalUnitId
                              && b.StartDate < endUtc
                              && b.EndDate > startUtc);

                return (true, "", overlap);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, false);
            }
        }
        public (bool Success, string Message, List<(DateTime Start, DateTime End)> Data) GetRanges(int rentalUnitId, DateTime fromUtc)
        {
            try
            {
                var rows = _db.Set<AvailabilityBlock>()
                    .AsNoTracking()
                    .Where(b => b.RentalUnitId == rentalUnitId && b.EndDate > fromUtc)
                    .Select(b => new { b.StartDate, b.EndDate })
                    .ToList();

                return (true, "", rows.Select(r => (r.StartDate, r.EndDate)).ToList());
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<(DateTime Start, DateTime End)>());
            }
        }

        public (bool Success, string Message) Add(AvailabilityBlock block)
        {
            try
            {
                _db.Set<AvailabilityBlock>().Add(block);
                _db.SaveChanges();
                _db.ChangeTracker.Clear();
                return (true, "Block added.");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message);
            }
        }

        public (bool Success, string Message) Remove(AvailabilityBlock block)
        {
            try
            {
                _db.Set<AvailabilityBlock>().Remove(block);
                _db.SaveChanges();
                _db.ChangeTracker.Clear();
                return (true, "Block removed.");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message);
            }
        }
    }
}