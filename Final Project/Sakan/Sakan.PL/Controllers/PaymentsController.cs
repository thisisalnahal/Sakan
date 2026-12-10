using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    public class PaymentsController : UserBaseController
    {
        private readonly IBookingPaymentsService _payments;
        public PaymentsController(IBookingPaymentsService payments) => _payments = payments;

        [HttpGet("Payments/ForBooking/{bookingId:int}")]
        public async Task<IActionResult> ForBooking(int bookingId)
        {
            var vm = await _payments.GetAsync(bookingId, CurrentUserId, User.IsInRole(Roles.Admin));
            if (vm is null) return NotFound();
            return View(vm);
        }
    }
}
