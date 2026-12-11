
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous] 
    public class ExploreController : Controller
    {
        private readonly IExploreService _exploreService;

        public ExploreController(IExploreService exploreService)
        {
            _exploreService = exploreService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ExploreFilterVM filter)
        {
            var result = await _exploreService.Search(filter);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return View(new ExploreVM { Filter = filter });
            }

            return View(result.Data);
        }

        
    }
}

