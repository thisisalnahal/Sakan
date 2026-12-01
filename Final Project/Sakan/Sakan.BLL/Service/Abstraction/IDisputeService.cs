using Sakan.BLL.ModelVM.Trust;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IDisputeService
    {
        (bool Success, string Message, List<DisputeListItemViewModel> Items, int TotalCount) GetPaged(
            DisputeStatus? status, DisputeType? type, int page = 1, int pageSize = 10);

        (bool Success, string Message, DisputeDetailsViewModel? Item) GetById(int id);

        (bool Success, string Message) TakeForReview(int id, string adminId);

        (bool Success, string Message, Stream? Data, string ContentType, string FileName) OpenEvidence(int evidenceId);
    }
}
