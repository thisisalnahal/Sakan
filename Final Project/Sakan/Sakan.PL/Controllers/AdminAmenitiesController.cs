using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Properties;

namespace Sakan.PL.Controllers
{
    public class AdminAmenitiesController : AdminBaseController
    {
        private readonly IAmenityService _amenityService;

        public AdminAmenitiesController(IAmenityService amenityService)
        {
            _amenityService = amenityService;
        }

        [HttpGet]
        public IActionResult Index(string? search, bool? isActive, int page = 1)
        {
            var result = _amenityService.GetList(search, isActive, page);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(new AmenityListViewModel());
            }
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AmenityFormViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create(AmenityFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = _amenityService.Create(model, AdminId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _amenityService.GetForEdit(id);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Data);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Edit(AmenityFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = _amenityService.Update(model, AdminId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Toggle(int id)
        {
            var result = _amenityService.ToggleActive(id, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}

