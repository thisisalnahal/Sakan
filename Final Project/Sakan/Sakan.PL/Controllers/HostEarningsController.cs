using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostEarningsController : UserBaseController
    {
        private readonly IHostEarningsService _earnings;
        public HostEarningsController(IHostEarningsService earnings) => _earnings = earnings;

        public async Task<IActionResult> Index() =>
            View(await _earnings.GetAsync(CurrentUserId));
    }
}