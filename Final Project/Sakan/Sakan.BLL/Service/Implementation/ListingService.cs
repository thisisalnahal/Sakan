using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ListingService : IListingService
    {
        private readonly IListingRepository _listingRepo;
        private readonly IAuditService _auditService;

        public ListingService(IListingRepository listingRepo, IAuditService auditService)
        {
            _listingRepo = listingRepo;
            _auditService = auditService;
        }

        public (bool Success, string Message, List<ListingListItemVM> Data, int TotalCount) Search(
            ListingStatus? status, string? term, int page, int pageSize)
        {
            var result = _listingRepo.Search(status, term, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<ListingListItemVM>(), 0);

            var items = result.Data.Select(l => new ListingListItemVM
            {
                Id = l.Id,
                Title = l.Title,
                UnitName = l.RentalUnit?.Name ?? string.Empty,
                Status = l.Status,
                Currency = l.Currency,
                CreatedAt = l.CreatedAt
            }).ToList();

            return (true, "", items, result.TotalCount);
        }

        public (bool Success, string Message, ListingDetailsVM? Data) GetDetails(int id)
        {
            var result = _listingRepo.GetDetails(id);
            if (!result.Success || result.Data == null)
                return (false, result.Message, null);

            var l = result.Data;
            var vm = new ListingDetailsVM
            {
                Id = l.Id,
                Title = l.Title,
                Description = l.Description,
                Status = l.Status,
                Currency = l.Currency,
                SecurityDepositAmount = l.SecurityDepositAmount,
                MinStayDays = l.MinStayDays,
                MaxStayDays = l.MaxStayDays,
                RequiresHostApproval = l.RequiresHostApproval,
                UnitName = l.RentalUnit?.Name ?? string.Empty,
                PolicyName = l.CancellationPolicy?.Name ?? string.Empty,
                CreatedAt = l.CreatedAt,
                PublishedAt = l.PublishedAt,
                Prices = l.Prices.Select(p => new ListingPriceVM
                {
                    Period = p.PricingPeriod,
                    Price = p.Price
                }).ToList(),
                Images = l.Images.Select(i => new ListingImageVM
                {
                    Id = i.Id,
                    StorageKey = i.StorageKey,
                    DisplayOrder = i.DisplayOrder,
                    IsPrimary = i.IsPrimary
                }).ToList()
            };

            return (true, "", vm);
        }

        public (bool Success, string Message) Suspend(int id, string reason, string adminId)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Reason is required.");

            var result = _listingRepo.GetById(id);
            if (!result.Success || result.Data == null)
                return (false, result.Message);

            if (result.Data.Status != ListingStatus.Published)
                return (false, "Only published listings can be suspended.");

            var update = _listingRepo.UpdateStatus(id, ListingStatus.Suspended);
            if (!update.Success)
                return update;

            return WriteAudit(adminId, "ListingSuspended", id, reason, "Listing suspended.");
        }

        public (bool Success, string Message) Unsuspend(int id, string reason, string adminId)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Reason is required.");

            var result = _listingRepo.GetById(id);
            if (!result.Success || result.Data == null)
                return (false, result.Message);

            if (result.Data.Status != ListingStatus.Suspended)
                return (false, "Only suspended listings can be unsuspended.");

            var update = _listingRepo.UpdateStatus(id, ListingStatus.Unpublished);
            if (!update.Success)
                return update;

            return WriteAudit(adminId, "ListingUnsuspended", id, reason, "Listing unsuspended.");
        }

        private (bool Success, string Message) WriteAudit(string adminId, string action, int listingId, string reason, string okMessage)
        {
            var audit = _auditService.Log(adminId, action, "Listing", listingId.ToString(), reason);
            if (!audit.Success)
                return (true, okMessage + " (audit log failed: " + audit.Message + ")");

            return (true, okMessage);
        }
    }
}