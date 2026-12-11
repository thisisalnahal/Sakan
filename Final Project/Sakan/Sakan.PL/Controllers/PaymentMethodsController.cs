using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class PaymentMethodsController : UserBaseController
    {
        private readonly IMyPaymentMethodService _service;

        public PaymentMethodsController(IMyPaymentMethodService service)
        {
            _service = service;
        }

        public IActionResult Index()
        {
            var (ok, message, list) = _service.GetMine(CurrentUserId);
            if (!ok)
                TempData["Error"] = message;

            return View(list);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new AddPaymentMethodVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(AddPaymentMethodVM vm, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var (ok, message) = _service.Add(CurrentUserId, vm);
                if (ok)
                {
                    TempData["Success"] = message;

                    // Coming from the booking page: go back to it (local urls only).
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        return LocalRedirect(returnUrl);

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, message);
            }

            // Never send the card number back to the browser.
            ModelState.Remove(nameof(vm.Number));
            vm.Number = string.Empty;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetDefault(int id)
        {
            var (ok, message) = _service.SetDefault(CurrentUserId, id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id)
        {
            var (ok, message) = _service.Deactivate(CurrentUserId, id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TopUp(int id, decimal amount)
        {
            var (ok, message) = _service.TopUp(CurrentUserId, id, amount);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}