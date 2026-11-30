using Microsoft.AspNetCore.Mvc;

namespace Sakan.PL.Controllers
{
    public class AdminDashboardController : AdminBaseController
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}