using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminUsersController : AdminBaseController
    {
        private readonly IUserAdminService _service;

        public AdminUsersController(IUserAdminService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index(string? term, bool? isActive, int page = 1)
        {
            var (ok, message, vm) = await _service.GetAll(term, isActive, page);
            if (!ok) TempData["Error"] = message;
            return View(vm);
        }

        public async Task<IActionResult> Details(string id)
        {
            var (ok, message, vm) = await _service.GetById(id);
            if (!ok || vm == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }
            ViewData["IsSelf"] = id == AdminId;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(string id, bool isActive)
        {
            var (ok, message) = await _service.SetActive(id, isActive, AdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRole(string id, string role)
        {
            var (ok, message) = await _service.AddRole(id, role, AdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRole(string id, string role)
        {
            var (ok, message) = await _service.RemoveRole(id, role, AdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
