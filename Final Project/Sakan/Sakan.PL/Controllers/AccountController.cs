using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _auth;

        public AccountController(IAuthService auth)
        {
            _auth = auth;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View(new RegisterVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message) = await _auth.Register(vm);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(vm);
            }

            TempData["Info"] = message;
            return RedirectToAction(nameof(VerifyEmail), new { email = vm.Email });
        }

        // ------------------------------------------------------------ Email verification

        [HttpGet]
        public IActionResult VerifyEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            return View(new VerifyCodeVM { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(VerifyCodeVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message) = await _auth.VerifyEmail(vm.Email, vm.Code);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                ModelState.Remove(nameof(vm.Code));
                vm.Code = string.Empty;
                return View(vm);
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendVerificationCode(string email)
        {
            var (ok, message) = await _auth.ResendVerificationCode(email);
            TempData[ok ? "Info" : "Error"] = message;
            return RedirectToAction(nameof(VerifyEmail), new { email });
        }

        // ------------------------------------------------------------ Login / logout

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM vm, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message, isAdmin, requiresVerification) = await _auth.Login(vm);
            if (!ok)
            {
                if (requiresVerification)
                {
                    TempData["Info"] = message;
                    return RedirectToAction(nameof(VerifyEmail), new { email = vm.Email });
                }

                ModelState.AddModelError(string.Empty, message);
                return View(vm);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return isAdmin
                ? RedirectToAction("Index", "AdminDashboard")
                : RedirectToAction("Index", "Home");
        }

        // ------------------------------------------------------------ Forgot password

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View(new ForgotPasswordVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var (_, message) = await _auth.SendPasswordResetCode(vm.Email);
            TempData["Info"] = message;
            return RedirectToAction(nameof(VerifyResetCode), new { email = vm.Email });
        }

        [HttpGet]
        public IActionResult VerifyResetCode(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(ForgotPassword));

            return View(new VerifyCodeVM { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyResetCode(VerifyCodeVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message) = await _auth.CheckPasswordResetCode(vm.Email, vm.Code);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                ModelState.Remove(nameof(vm.Code));
                vm.Code = string.Empty;
                return View(vm);
            }

            // Code is good: show the "new password" form. Email + code travel in hidden fields.
            ModelState.Clear();
            return View(nameof(ResetPassword), new ResetPasswordVM { Email = vm.Email, Code = vm.Code });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendPasswordResetCode(string email)
        {
            var (_, message) = await _auth.SendPasswordResetCode(email);
            TempData["Info"] = message;
            return RedirectToAction(nameof(VerifyResetCode), new { email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message) = await _auth.ResetPassword(vm);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(vm);
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Login));
        }

        // ------------------------------------------------------------ Other

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BecomeHost()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction(nameof(Login));

            var (ok, message) = await _auth.BecomeHost(userId);
            TempData[ok ? "Success" : "Error"] = message;
            return ok
                ? RedirectToAction(nameof(Login))
                : RedirectToAction("Index", "Profile");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _auth.Logout();
            return RedirectToAction(nameof(Login));
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
