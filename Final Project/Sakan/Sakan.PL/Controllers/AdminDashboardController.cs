using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminDashboardController : AdminBaseController
    {
        private readonly IDashboardService _service;

        public AdminDashboardController(IDashboardService service)
        {
            _service = service;
        }

        public IActionResult Index()
        {
            var (ok, message, vm) = _service.Get();
            if (!ok)
                TempData["Error"] = message;

            return View(vm);
        }
    }
}