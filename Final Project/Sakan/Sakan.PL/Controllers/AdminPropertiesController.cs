using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Properties;

namespace Sakan.PL.Controllers
{
    public class AdminPropertiesController : AdminBaseController
    {
        private readonly IPropertyService _propertyService;

        public AdminPropertiesController(IPropertyService propertyService)
        {
            _propertyService = propertyService;
        }

        [HttpGet]
        public IActionResult Index(string? governorate, string? propertyType, bool? isActive, int page = 1)
        {
            var result = _propertyService.GetList(governorate, propertyType, isActive, page);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(new PropertyListViewModel());
            }
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _propertyService.GetDetails(id);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Data);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Toggle(int id)
        {
            var result = _propertyService.ToggleActive(id, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
} 

