using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Properties;

namespace Sakan.PL.Controllers
{
    public class AdminPoliciesController : AdminBaseController
    {
        private readonly ICancellationPolicyService _policyService;

        public AdminPoliciesController(ICancellationPolicyService policyService)
        {
            _policyService = policyService;
        }

        [HttpGet]
        public IActionResult Index(bool? isActive, int page = 1)
        {
            var result = _policyService.GetList(isActive, page);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(new PolicyListViewModel());
            }
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _policyService.GetDetails(id);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // start with one row; the view adds/removes rows with JS
            var model = new PolicyFormViewModel
            {
                Rules = new List<PolicyRuleViewModel> { new PolicyRuleViewModel() }
            };
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create(PolicyFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = _policyService.Create(model, AdminId);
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
            var result = _policyService.ToggleActive(id, AdminId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

