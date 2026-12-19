using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Notifications;

namespace Sakan.BLL.Service.Implementation
{
    internal class NotificationService : INotificationService
    {
        private const int MaxTitle = 150;
        private const int MaxMessage = 500;
        private const int MaxLink = 300;

        private readonly ApplicationDbContext _context;
        private readonly INotificationPublisher _publisher;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            ApplicationDbContext context,
            INotificationPublisher publisher,
            ILogger<NotificationService> logger)
        {
            _context = context;
            _publisher = publisher;
            _logger = logger;
        }

        public async Task Notify(string? userId, NotificationType type, string title, string message, string? link = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            Notification? entity = null;
            try
            {
                entity = new Notification
                {
                    UserId = userId,
                    Type = type,
                    Title = Trim(title, MaxTitle),
                    Message = Trim(message, MaxMessage),
                    Link = IsLocalLink(link) ? Trim(link!, MaxLink) : null,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Notifications.Add(entity);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not save a {Type} notification for user {UserId}", type, userId);

                // A failed entity left in the tracker would poison the next SaveChanges of this request.
                if (entity != null)
                    _context.Entry(entity).State = EntityState.Detached;
                return;
            }

            // Stored. Pushing is best effort: the user also sees it the next time they open the bell.
            await PushAsync(userId, entity);
        }

        public async Task NotifyAdmins(NotificationType type, string title, string message, string? link = null)
        {
            List<string> adminIds;
            try
            {
                adminIds = await (from userRole in _context.UserRoles
                                  join role in _context.Roles on userRole.RoleId equals role.Id
                                  where role.Name == Roles.Admin
                                  select userRole.UserId)
                    .Distinct()
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not look up the admins to notify about a {Type} notification", type);
                return;
            }

            foreach (var adminId in adminIds)
                await Notify(adminId, type, title, message, link);
        }

        public async Task NotifyOrRefresh(string? userId, NotificationType type, string title, string message, string? link = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            var localLink = IsLocalLink(link) ? Trim(link!, MaxLink) : null;

            Notification? entity = null;
            try
            {
                // One unread entry per conversation: a second message refreshes the row the reader
                // has not opened yet instead of stacking a row for every single message.
                if (localLink != null)
                {
                    entity = await _context.Notifications.FirstOrDefaultAsync(n => n.UserId == userId
                        && n.Type == type
                        && !n.IsRead
                        && n.Link == localLink);
                }

                var now = DateTime.UtcNow;
                if (entity == null)
                {
                    entity = new Notification
                    {
                        UserId = userId,
                        Type = type,
                        IsRead = false
                    };

                    _context.Notifications.Add(entity);
                }

                // Refreshed in place: the bell and the list show the newest text at the newest time.
                entity.Title = Trim(title, MaxTitle);
                entity.Message = Trim(message, MaxMessage);
                entity.Link = localLink;
                entity.CreatedAt = now;

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not save a {Type} notification for user {UserId}", type, userId);

                if (entity != null)
                    _context.Entry(entity).State = EntityState.Detached;
                return;
            }

            await PushAsync(userId, entity);
        }

        // Best effort: the user also sees the notification the next time they open the bell.
        private async Task PushAsync(string userId, Notification entity)
        {
            try
            {
                var unread = await GetUnreadCount(userId);
                await _publisher.PublishAsync(userId, ToVM(entity), unread);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not push notification {Id} to user {UserId}", entity.Id, userId);
            }
        }

        public Task<int> GetUnreadCount(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Task.FromResult(0);

            return _context.Notifications
                .AsNoTracking()
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task<List<NotificationVM>> GetRecent(string userId, int take = 8)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new List<NotificationVM>();

            var rows = await _context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Take(Math.Clamp(take, 1, 50))
                .ToListAsync();

            return rows.Select(ToVM).ToList();
        }

        public async Task<NotificationPageVM> GetPage(string userId, int page, int pageSize = 20)
        {
            pageSize = Math.Clamp(pageSize, 5, 100);
            page = Math.Max(page, 1);

            var vm = new NotificationPageVM { Page = page, PageSize = pageSize };
            if (string.IsNullOrWhiteSpace(userId))
                return vm;

            var query = _context.Notifications.AsNoTracking().Where(n => n.UserId == userId);

            vm.Total = await query.CountAsync();
            vm.UnreadCount = await query.CountAsync(n => !n.IsRead);

            var rows = await query
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            vm.Items = rows.Select(ToVM).ToList();
            return vm;
        }

        public async Task<(bool Found, string? Link)> MarkRead(string userId, int notificationId)
        {
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

            if (notification == null)
                return (false, null);

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return (true, notification.Link);
        }

        public async Task MarkAllRead(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            var now = DateTime.UtcNow;
            await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, now));
        }

        private static NotificationVM ToVM(Notification n) => new()
        {
            Id = n.Id,
            Type = n.Type.ToString(),
            Title = n.Title,
            Message = n.Message,
            Link = n.Link,
            IsRead = n.IsRead,
            // SQL Server returns Unspecified; mark it UTC so the browser converts it correctly.
            CreatedAt = DateTime.SpecifyKind(n.CreatedAt, DateTimeKind.Utc)
        };

        private static string Trim(string text, int max)
            => text.Length <= max ? text : text[..(max - 1)] + "…";

        // Only same-site paths: a notification must never send someone to another site.
        private static bool IsLocalLink(string? link)
            => !string.IsNullOrWhiteSpace(link)
               && link.StartsWith('/')
               && !link.StartsWith("//")
               && !link.StartsWith("/\\");
    }
}
