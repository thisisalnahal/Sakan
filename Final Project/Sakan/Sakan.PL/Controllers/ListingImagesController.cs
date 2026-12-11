
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous] 
    public class ListingImagesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly BLL.Service.Abstraction.IFileStorageService _files;
        private readonly IListingImageService _imageService;

        public ListingImagesController(ApplicationDbContext db, BLL.Service.Abstraction.IFileStorageService files)
        public ListingImagesController(IListingImageService imageService)
        {
            _db = db;
            _files = files;
            _imageService = imageService;
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Client)]
        [HttpGet]
        public IActionResult Get(int id)
        {
            var listing = _db.Listings
                .AsNoTracking()
                .Include(l => l.RentalUnit)
                    .ThenInclude(u => u.Property)
                .Include(l => l.Images)
                .FirstOrDefault(l => l.Id == id);

            if (listing == null)
                return NotFound();

            var isOwner = User.Identity?.IsAuthenticated == true
                && listing.RentalUnit.Property.HostId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (listing.Status != ListingStatus.Published && !isOwner && !User.IsInRole(Roles.Admin))
                return NotFound();

            var image = listing.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .FirstOrDefault();

            if (image == null)
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole(Roles.Admin);
            var result = _imageService.Open(id, userId, isAdmin);
            if (!result.Success || result.Data == null)
                return NotFound();

            var opened = _files.Open(image.StorageKey);
            if (!opened.Success || opened.Data == null)
                return NotFound();
            Response.Headers["Cache-Control"] = result.IsPublic
                ? "public, max-age=3600"
                : "private, no-store";

            return File(opened.Data, BLL.Helper.FileTypeHelper.GetContentType(image.StorageKey));
            return File(result.Data, result.ContentType);
        }
    }
}

