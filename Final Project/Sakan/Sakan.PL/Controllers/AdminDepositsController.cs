using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminDepositsController : AdminBaseController
    {
        private readonly IDepositService _deposits;
        public AdminDepositsController(IDepositService deposits) => _deposits = deposits;

        public async Task<IActionResult> Index(string? status, int page = 1)
            => View(await _deposits.GetIndexAsync(status, page));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Release(int id)
        {
            var result = await _deposits.ReleaseAsync(id, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
