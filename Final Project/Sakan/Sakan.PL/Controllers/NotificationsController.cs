using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class NotificationsController : UserBaseController
    {
        private readonly INotificationService _notifications;

        public NotificationsController(INotificationService notifications)
        {
            _notifications = notifications;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            var model = await _notifications.GetPage(CurrentUserId, page);
            return View(model);
        }

        /// <summary>Feeds the navbar bell: the unread count plus the latest notifications.</summary>
        [HttpGet]
        public async Task<IActionResult> Recent()
        {
            var items = await _notifications.GetRecent(CurrentUserId);
            var unread = await _notifications.GetUnreadCount(CurrentUserId);
            return Json(new { unread, items });
        }

        /// <summary>Marks the notification read, then goes to the page it points to.</summary>
        [HttpGet]
        public async Task<IActionResult> Open(int id)
        {
            var (found, link) = await _notifications.MarkRead(CurrentUserId, id);

            if (found && !string.IsNullOrWhiteSpace(link) && Url.IsLocalUrl(link))
                return LocalRedirect(link);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            await _notifications.MarkRead(CurrentUserId, id);
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            await _notifications.MarkAllRead(CurrentUserId);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Ok();

            return RedirectToAction(nameof(Index));
        }
    }
}
