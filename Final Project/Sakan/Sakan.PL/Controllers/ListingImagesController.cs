using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sakan.DAL.Constants;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Listing;

namespace Sakan.PL.Controllers
{
    public class ListingImagesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly BLL.Service.Abstraction.IFileStorageService _files;

        public ListingImagesController(ApplicationDbContext db, BLL.Service.Abstraction.IFileStorageService files)
        {
            _db = db;
            _files = files;
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Client)]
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
                return NotFound();

            var opened = _files.Open(image.StorageKey);
            if (!opened.Success || opened.Data == null)
                return NotFound();

            return File(opened.Data, BLL.Helper.FileTypeHelper.GetContentType(image.StorageKey));
        }
    }
}
