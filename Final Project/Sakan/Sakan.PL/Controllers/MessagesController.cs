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
            var (ok, message) = await _messages.Send(CurrentUserId, id, content);

            if (ok)
            {
                TempData["Success"] = message;

                // Tell the other side of the conversation that something arrived.
                await _hub.Clients.Group(ChatHub.GroupName(id)).SendAsync("NewMessage", id);
            }
            else
            {
                TempData["Error"] = message;
            }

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
    }
}