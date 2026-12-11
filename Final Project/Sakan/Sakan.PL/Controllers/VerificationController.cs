using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class VerificationController : UserBaseController
    {
        private readonly IMyVerificationService _service;
        private readonly IFileStorageService _files;

        public VerificationController(IMyVerificationService service, IFileStorageService files)
        {
            _service = service;
            _files = files;
        }

        public IActionResult Index()
        {
            var (ok, message, vm) = _service.GetStatus(CurrentUserId);
            if (!ok)
                TempData["Error"] = message;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Submit(SubmitVerificationVM vm, IFormFile? front, IFormFile? back)
        {
            if (front == null || front.Length == 0)
            {
                TempData["Error"] = "Please choose the front image.";
                return RedirectToAction(nameof(Index));
            }

            var hasBack = back != null && back.Length > 0;

            using var frontStream = front.OpenReadStream();
            using var backStream = hasBack ? back!.OpenReadStream() : null;

            var (ok, message) = _service.Submit(
                CurrentUserId, vm.DocumentType,
                frontStream, front.FileName, front.Length,
                backStream, hasBack ? back!.FileName : null, hasBack ? back!.Length : 0);

            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Document(int id, string side)
        {
            var (ok, _, key) = _service.GetDocumentKey(CurrentUserId, id, side);
            if (!ok)
                return NotFound();

            var (opened, _, stream) = _files.Open(key);
            if (!opened || stream == null)
                return NotFound();

            Response.Headers["Cache-Control"] = "private, no-store";
            return File(stream, FileTypeHelper.GetContentType(key));
        }
    }
}