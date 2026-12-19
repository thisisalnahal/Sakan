using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.PL.Hubs;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest + "," + Roles.Host)]
    public class MessagesController : UserBaseController
    {
        private readonly IMessageService _messages;
        private readonly IHubContext<ChatHub> _hub;

        public MessagesController(IMessageService messages, IHubContext<ChatHub> hub)
        {
            _messages = messages;
            _hub = hub;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (ok, message, data) = await _messages.GetConversations(CurrentUserId);

            if (!ok)
                TempData["Error"] = message;

            return View(data ?? new List<ConversationCardVM>());
        }

        [HttpGet]
        public async Task<IActionResult> Thread(int id)
        {
            var (ok, message, data) = await _messages.GetThread(CurrentUserId, id);

            if (!ok || data == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            await _messages.MarkRead(CurrentUserId, id);

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string content)
        {
            var (ok, message, sent) = await _messages.Send(CurrentUserId, id, content);

            if (!ok)
            {
                // The composer posts with fetch, so the reason goes back to the page and the typed
                // text stays in the box. A plain form post keeps the old redirect.
                if (IsAjax)
                    return UnprocessableEntity(new { ok = false, error = message });

                TempData["Error"] = message;
                return RedirectToAction(nameof(Thread), new { id });
            }

            // Tell the other side of the conversation that something arrived.
            await _hub.Clients.Group(ChatHub.GroupName(id)).SendAsync("NewMessage", id);

            if (IsAjax)
                return Json(new { ok = true, message = sent });

            // No JavaScript: the same post still works, it just reloads the thread. No banner.
            return RedirectToAction(nameof(Thread), new { id });
        }

        /// <summary>The thread's messages as JSON, used by the live update script.</summary>
        [HttpGet]
        public async Task<IActionResult> Items(int id)
        {
            var (ok, _, data) = await _messages.GetThread(CurrentUserId, id);

            if (!ok || data == null)
                return NotFound();

            return Json(data.Messages);
        }

        /// <summary>
        /// Everything a page needs to resync after a dropped connection: the navbar Messages badge,
        /// the bell badge and one entry per inbox row.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Counters()
            => Json(await _messages.GetCounters(CurrentUserId));

        /// <summary>
        /// Marks the conversation read without leaving the page, for the case where the reader is
        /// looking at the thread while a message arrives. The service pushes the new counters to
        /// the caller's own tabs, so the badge and the bell drop on their own.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var (ok, message) = await _messages.MarkRead(CurrentUserId, id);

            if (!ok)
                return UnprocessableEntity(new { ok = false, error = message });

            return Json(new { ok = true, counters = await _messages.GetCounters(CurrentUserId) });
        }

        private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";
    }
}