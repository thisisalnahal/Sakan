using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Services.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminPenaltiesController : AdminBaseController
    {
        private readonly IPenaltyService _penalties;
        public AdminPenaltiesController(IPenaltyService penalties) => _penalties = penalties;

        public async Task<IActionResult> Index(string? status, string? host, int page = 1)
            => View(await _penalties.GetIndexAsync(status, host, page));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Waive(int id, string? reason)
        {
            var result = await _penalties.WaiveAsync(id, reason, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
