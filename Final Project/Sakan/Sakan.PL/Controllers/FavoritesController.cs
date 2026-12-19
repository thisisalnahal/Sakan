using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class FavoritesController : UserBaseController
    {
        private readonly IFavoriteService _favorites;

        public FavoritesController(IFavoriteService favorites)
        {
            _favorites = favorites;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await _favorites.GetWishlist(CurrentUserId);
            if (!result.Success)
                TempData["Error"] = result.Message;

            return View(result.Data ?? new List<Sakan.BLL.ModelVM.Listings.ListingCardVM>());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Toggle(int id, string? returnUrl)
        {
            var result = _favorites.Toggle(CurrentUserId, id);

            if (Request.Headers["X-Requested-With"] == "fetch")
            {
                return Json(new
                {
                    success = result.Success,
                    isFavorite = result.Data,
                    message = result.Message
                });
            }

            if (result.Success)
                TempData["Success"] = result.Message;
            else
                TempData["Error"] = result.Message;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }

    }
}
