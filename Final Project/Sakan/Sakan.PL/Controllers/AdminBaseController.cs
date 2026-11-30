using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.DAL.Constants;
using System.Security.Claims;

namespace Sakan.PL.Controllers
{
    //[Authorize(Roles = Roles.Admin)]
    public abstract class AdminBaseController : Controller
    {
        // Id of the signed-in admin (for the audit log, ReviewedById, ...)
        protected string AdminId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }
}