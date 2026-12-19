using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Listings;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.ViewComponents
{
    // The heart on a listing card. Reads the signed-in user's saved listing ids once per
    // request and keeps them in HttpContext.Items, so a grid of cards costs one query.
    public class FavoriteButtonViewComponent : ViewComponent
    {
        private const string CacheKey = "sk.favorite.listingIds";

        private readonly IFavoriteService _favorites;

        public FavoriteButtonViewComponent(IFavoriteService favorites) => _favorites = favorites;

        public IViewComponentResult Invoke(int listingId)
        {
            var userId = UserClaimsPrincipal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var authenticated = UserClaimsPrincipal?.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(userId);

            var model = new FavoriteButtonVM
            {
                ListingId = listingId,
                IsAuthenticated = authenticated
            };

            if (authenticated)
            {
                if (HttpContext.Items[CacheKey] is not HashSet<int> ids)
                {
                    var result = _favorites.GetFavoriteIds(userId!);
                    ids = result.Success && result.Data != null ? result.Data : new HashSet<int>();
                    HttpContext.Items[CacheKey] = ids;
                }

                model.IsFavorite = ids.Contains(listingId);
            }

            return View(model);
        }
    }
}
