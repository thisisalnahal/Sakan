using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminAuditLogController : AdminBaseController
    {
        private readonly IAuditLogAdminService _service;

        public AdminAuditLogController(IAuditLogAdminService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index(string? actorId, string? entityType, DateTime? fromDate, DateTime? toDate, int page = 1)
        {
            var (ok, message, vm) = await _service.GetAll(actorId, entityType, fromDate, toDate, page);
            if (!ok) TempData["Error"] = message;
            return View(vm);
        }
    }
}
