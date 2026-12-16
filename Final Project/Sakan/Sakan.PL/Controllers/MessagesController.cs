using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Sakan.BLL.Helper;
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

            // Reading the thread clears its unread messages, so the other tabs clear the badge too.
            await NotifyInboxChanged(id, CurrentUserId);

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string content)
        {
            var (ok, message, recipientId) = await _messages.Send(CurrentUserId, id, content);

            if (ok)
            {
                TempData["Success"] = message;

                // The thread of this booking, if it is open anywhere, re-fetches its messages.
                await _hub.Clients.Group(ChatHub.GroupName(id)).SendAsync("NewMessage", id);

                // Every other page of both sides asks for a fresh inbox summary (list + badge).
                await NotifyInboxChanged(id, CurrentUserId, recipientId);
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

        /// <summary>The inbox as JSON: the unread total plus one card per conversation.</summary>
        [HttpGet]
        public async Task<IActionResult> Summary()
        {
            var (_, _, data) = await _messages.GetConversations(CurrentUserId);
            var unreadCount = await _messages.GetUnreadCount(CurrentUserId);

            var conversations = (data ?? new List<ConversationCardVM>())
                .Select(c => new
                {
                    bookingId = c.BookingId,
                    url = Url.Action(nameof(Thread), "Messages", new { id = c.BookingId }),
                    otherPartyName = c.OtherPartyName,
                    listingTitle = c.ListingTitle,
                    lastMessage = c.LastMessage,
                    lastMessageAtText = EgyptTime.Format(c.LastMessageAt),
                    isOpen = c.IsOpen,
                    unreadCount = c.UnreadCount
                })
                .ToList();

            return Json(new { unreadCount, conversations });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            await _messages.MarkRead(CurrentUserId, id);

            var unreadCount = await _messages.GetUnreadCount(CurrentUserId);

            await NotifyInboxChanged(id, CurrentUserId);

            return Json(new { unreadCount });
        }

        private async Task NotifyInboxChanged(int bookingId, params string?[] userIds)
        {
            var groups = userIds
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Distinct();

            foreach (var userId in groups)
                await _hub.Clients.Group(ChatHub.UserGroupName(userId!)).SendAsync("InboxChanged", bookingId);
        }
    }
}