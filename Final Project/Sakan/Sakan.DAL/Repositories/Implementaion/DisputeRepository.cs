using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Dispute;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class DisputeRepository : IDisputeRepository
    {
        private readonly ApplicationDbContext Db;

        public DisputeRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public (bool, string?) Create(Dispute dispute)
        {
            try
            {
                Db.Disputes.Add(dispute);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?) Edit(Dispute newDispute, int oldDisputeId)
        {
            try
            {
                var oldDispute = Db.Disputes.FirstOrDefault(a => a.Id == oldDisputeId);
                if (oldDispute == null)
                    return (true, "There is no Data :(");

                oldDispute.BookingId = newDispute.BookingId;
                oldDispute.DisputeType = newDispute.DisputeType;
                oldDispute.ReportedById = newDispute.ReportedById;
                oldDispute.Category = newDispute.Category;
                oldDispute.Description = newDispute.Description;
                oldDispute.ClaimedAmount = newDispute.ClaimedAmount;
                oldDispute.CounterpartyResponse = newDispute.CounterpartyResponse;
                oldDispute.RespondedAt = newDispute.RespondedAt;
                oldDispute.Status = newDispute.Status;
                oldDispute.ReviewDueAt = newDispute.ReviewDueAt;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?, List<Dispute>?) GetAll()
        {
            try
            {
                var result = Db.Disputes.ToList();
                if (result.Count > 0)
                    return (false, null, result);
                return (true, "There is no Data :(", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        // Now loads everything the details page and the Resolve screen need.
        // Note: we do NOT use Booking.SecurityDeposit here (see GetDepositAmounts below).
        public (bool, string?, Dispute?) GetById(int DisputeId)
        {
            try
            {
                var result = Db.Disputes
                    .Include(d => d.ReportedBy)
                    .Include(d => d.Resolution)
                    .Include(d => d.Evidences)
                    .Include(d => d.Booking).ThenInclude(b => b.Guest)
                    .Include(d => d.Booking).ThenInclude(b => b.Listing)
                        .ThenInclude(l => l.RentalUnit)
                        .ThenInclude(u => u.Property)
                        .ThenInclude(p => p.Host)
                    .FirstOrDefault(a => a.Id == DisputeId);

                if (result != null)
                    return (false, null, result);
                return (true, "There is no Data :(", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        public (bool, string?) Delete(int DisputeId)
        {
            try
            {
                var result = Db.Disputes.FirstOrDefault(a => a.Id == DisputeId);
                if (result == null)
                    return (true, "There is no Data :(");

                Db.Disputes.Remove(result);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool, string?, List<Dispute>?, int) GetPaged(DisputeStatus? status, DisputeType? type, int page, int pageSize)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;

                IQueryable<Dispute> query = Db.Disputes
                    .AsNoTracking()
                    .Include(d => d.ReportedBy);

                if (status.HasValue)
                    query = query.Where(d => d.Status == status.Value);
                if (type.HasValue)
                    query = query.Where(d => d.DisputeType == type.Value);

                var total = query.Count();
                var items = query
                    .OrderByDescending(d => d.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return (false, null, items, total);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null, 0);
            }
        }

        // Reads the deposit by BookingId on purpose. The Booking.SecurityDeposit navigation is mapped to a
        // duplicate shadow FK (BookingId1) in the current model, so it comes back null.
        public (bool, string?, decimal?, decimal?) GetDepositAmounts(int bookingId)
        {
            try
            {
                var deposit = Db.SecurityDeposits
                    .AsNoTracking()
                    .FirstOrDefault(s => s.BookingId == bookingId);

                if (deposit == null)
                    return (false, null, null, null);
                return (false, null, deposit.Amount, deposit.CapturedAmount);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null, null);
            }
        }
    }
}
