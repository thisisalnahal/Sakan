using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.ModelVM.Trust
{
    public class DisputeIndexViewModel
    {
        public List<DisputeListItemViewModel> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();
        public DisputeStatus? Status { get; set; }
        public DisputeType? Type { get; set; }
    }
}
