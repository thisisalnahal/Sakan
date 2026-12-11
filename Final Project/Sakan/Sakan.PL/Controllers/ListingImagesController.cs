using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous]
    public class ListingImagesController : Controller
    {
        private readonly IListingImageService _imageService;

        public ListingImagesController(IListingImageService imageService)
        {
            _imageService = imageService;
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Client)]
        [HttpGet]
        public IActionResult Get(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole(Roles.Admin);
            var result = _imageService.Open(id, userId, isAdmin);

            if (!result.Success || result.Data == null)
                return NotFound();

            Response.Headers["Cache-Control"] = result.IsPublic
                ? "public, max-age=3600"
                : "private, no-store";

            return File(result.Data, result.ContentType);
        }
    }
}

