using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminLedgerController : AdminBaseController
    {
        private readonly ILedgerService _ledger;
        public AdminLedgerController(ILedgerService ledger) => _ledger = ledger;

        public async Task<IActionResult> Index(string? type, string? status, int? bookingId, DateTime? from, DateTime? to, int page = 1)
            => View(await _ledger.GetIndexAsync(type, status, bookingId, from, to, page));

        public async Task<IActionResult> Booking(int id)
        {
            var vm = await _ledger.GetBookingLedgerAsync(id);
            if (vm is null)
            {
                TempData["Error"] = "Booking not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(vm);
        }
    }
}