using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.PL.Controllers
{
    public class AdminDisputesController : AdminBaseController
    {
        private const int PageSize = 10;


        private readonly IDisputeService _disputeService;
        private readonly IResolutionService _resolutionService;

        public AdminDisputesController(IDisputeService disputeService, IResolutionService resolutionService)
        {
            _disputeService = disputeService;
            _resolutionService = resolutionService;
        }

        //  list
        [HttpGet]
        public IActionResult Index(DisputeStatus? status, DisputeType? type, int page = 1)
        {
            if (page < 1) page = 1;

            var (success, message, items, total) = _disputeService.GetPaged(status, type, page, PageSize);
            if (!success)
                TempData["Error"] = message;

            var model = new DisputeIndexViewModel
            {
                Items = items,
                Status = status,
                Type = type,
                Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total }
            };
            return View(model);
        }

        //  details
        [HttpGet]
        public IActionResult Details(int id)
        {
            var (success, message, item) = _disputeService.GetById(id);
            if (!success || item == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }
            return View(item);
        }

        //  take for review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TakeForReview(int id)
        {
            var (success, message) = _disputeService.TakeForReview(id, AdminId);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        //  resolve
        [HttpGet]
        public IActionResult Resolve(int id)
        {
            var (success, message, model) = _resolutionService.GetResolveForm(id);
            if (!success || model == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Details), new { id });
            }
            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Resolve(ResolveViewModel model)
        {
            if (!ModelState.IsValid)
                return ShowResolveForm(model, null);

            var (success, message) = _resolutionService.Resolve(model, AdminId);
            if (success)
            {
                TempData["Success"] = message;
                return RedirectToAction(nameof(Details), new { id = model.DisputeId });
            }

            return ShowResolveForm(model, message);
        }

        [HttpGet]
        public IActionResult Evidence(int id, int disputeId)
        {
            var (success, message, data, contentType, fileName) = _disputeService.OpenEvidence(id);
            if (!success || data == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Details), new { id = disputeId });
            }

            return File(data, string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType, fileName);
        }

        private IActionResult ShowResolveForm(ResolveViewModel posted, string? error)
        {
            var (success, message, form) = _resolutionService.GetResolveForm(posted.DisputeId);
            if (!success || form == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Details), new { id = posted.DisputeId });
            }

            form.Decision = posted.Decision;
            form.GuestRefundAmount = posted.GuestRefundAmount;
            form.HostReleaseAmount = posted.HostReleaseAmount;
            form.DepositCapturedAmount = posted.DepositCapturedAmount;
            form.AdminNotes = posted.AdminNotes;
            form.BlockStartDate = posted.BlockStartDate;
            form.BlockEndDate = posted.BlockEndDate;

            if (!string.IsNullOrEmpty(error))
                ModelState.AddModelError(string.Empty, error);

            return View(nameof(Resolve), form);
        }
    }
}
