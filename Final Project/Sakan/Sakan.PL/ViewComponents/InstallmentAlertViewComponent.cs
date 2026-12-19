using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.ViewComponents
{
    public class InstallmentAlertViewComponent : ViewComponent
    {
        private readonly IBookingInstallmentService _installments;
        private readonly ILogger<InstallmentAlertViewComponent> _logger;

        public InstallmentAlertViewComponent(
            IBookingInstallmentService installments,
            ILogger<InstallmentAlertViewComponent> logger)
        {
            _installments = installments;
            _logger = logger;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // This component runs in the layout of every page, so a failed query must never take
            // the page down with it: the alert is skipped and the failure is logged instead.
            try
            {
                var user = HttpContext.User;
                if (!user.IsInRole(Roles.Guest))
                    return Content(string.Empty);

                var guestId = user.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(guestId))
                    return Content(string.Empty);

                var result = await _installments.GetPastDueAlertAsync(guestId);
                if (!result.Success)
                {
                    _logger.LogError("Could not load the installment payment alert for guest {GuestId}: {Message}",
                        guestId, result.Message);
                    return Content(string.Empty);
                }

                return result.Data == null ? Content(string.Empty) : View(result.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not render the installment payment alert");
                return Content(string.Empty);
            }
        }
    }
}
