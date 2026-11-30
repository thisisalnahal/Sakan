using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Services.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminPayoutsController : AdminBaseController
    {
        private readonly IPayoutService _payouts;
        public AdminPayoutsController(IPayoutService payouts) => _payouts = payouts;

        public async Task<IActionResult> Index(string? status, string? type, string? host, int page = 1)
            => View(await _payouts.GetIndexAsync(status, type, host, page));

        public async Task<IActionResult> Details(int id)
        {
            var vm = await _payouts.GetDetailsAsync(id);
            if (vm is null)
            {
                TempData["Error"] = "Payout not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Release(int id)
        {
            var result = await _payouts.ReleaseAsync(id, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}