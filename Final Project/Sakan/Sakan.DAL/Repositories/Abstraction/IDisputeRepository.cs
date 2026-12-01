using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IDisputeRepository
    {
        (bool, string?) Create(Dispute dispute);
        (bool, string?) Edit(Dispute newDispute, int oldDisputeId);
        (bool, string?, List<Dispute>?) GetAll();
        (bool, string?, Dispute?) GetById(int DisputeId);
        (bool, string?) Delete(int DisputeId);

        // NEW: one page of disputes (filters are optional). Last value = total count before paging.
        // An empty result is NOT an error: it returns (false, null, empty list, 0).
        (bool, string?, List<Dispute>?, int) GetPaged(DisputeStatus? status, DisputeType? type, int page, int pageSize);

        // NEW: deposit Amount and CapturedAmount of a booking (both null if the booking has no deposit row yet).
        (bool, string?, decimal?, decimal?) GetDepositAmounts(int bookingId);
    }
}
