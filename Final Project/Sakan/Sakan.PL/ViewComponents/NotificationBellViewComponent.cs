using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.ViewComponents
{
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly INotificationService _notifications;
        private readonly ILogger<NotificationBellViewComponent> _logger;

        public NotificationBellViewComponent(INotificationService notifications, ILogger<NotificationBellViewComponent> logger)
        {
            _notifications = notifications;
            _logger = logger;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = HttpContext.User;
            if (user.Identity?.IsAuthenticated != true)
                return Content(string.Empty);

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Content(string.Empty);

            // The bell is decoration on every page: if the count cannot be read (for example a deploy
            // that is ahead of its database migration), hide the bell instead of failing the whole page.
            try
            {
                var unread = await _notifications.GetUnreadCount(userId);
                return View(unread);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load the notification count for user {UserId}", userId);
                return Content(string.Empty);
            }
        }
    }
}
