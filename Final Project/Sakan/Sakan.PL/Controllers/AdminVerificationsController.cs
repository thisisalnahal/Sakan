using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminVerificationsController : AdminBaseController
    {
        private readonly IVerificationAdminService _service;
        private readonly IFileStorageService _files;

        public AdminVerificationsController(IVerificationAdminService service, IFileStorageService files)
        {
            _service = service;
            _files = files;
        }

        public IActionResult Index(string? status = "Pending", int page = 1)
        {
            var (ok, message, vm) = _service.GetAll(status, page);
            if (!ok) TempData["Error"] = message;
            return View(vm);
        }

        public IActionResult Review(int id)
        {
            var (ok, message, vm) = _service.GetById(id);
            if (!ok || vm == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }
            return View(vm);
        }

        public IActionResult Document(int id, string side)
        {
            var (ok, _, key) = _service.GetDocumentKey(id, side);
            if (!ok) return NotFound();
            var (opened, _, stream) = _files.Open(key);
            if (!opened || stream == null) return NotFound();
            Response.Headers["Cache-Control"] = "private, no-store";
            return File(stream, FileTypeHelper.GetContentType(key));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Approve(int id)
        {
            var (ok, message) = _service.Approve(id, AdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return ok ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Review), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reject(RejectVerificationVM vm)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please choose a reason.";
                return RedirectToAction(nameof(Review), new { id = vm.Id });
            }
            var (ok, message) = _service.Reject(vm, AdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return ok ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Review), new { id = vm.Id });
        }
    }
}
