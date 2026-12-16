using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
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
        public IActionResult Index(string? governorate, string? propertyType, bool? isActive, string? approvalStatus, int page = 1) // MODIFIED: approvalStatus added
        {
            var result = _propertyService.GetList(governorate, propertyType, isActive, page, approvalStatus); // MODIFIED: passes approvalStatus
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

        // NEW: approve a pending property
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Approve(int id)
        {
            var result = _propertyService.SetApproval(id, true, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        // NEW: reject a property
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Reject(int id)
        {
            var result = _propertyService.SetApproval(id, false, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}