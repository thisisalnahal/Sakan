namespace Sakan.BLL.ModelVM
{
    public class NotificationVM
    {
        public int Id { get; set; }

        /// <summary>The NotificationType name, used by the client to pick an icon and a colour.</summary>
        public string Type { get; set; } = "General";

        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Link { get; set; }
        public bool IsRead { get; set; }

        /// <summary>Always UTC.</summary>
        public DateTime CreatedAt { get; set; }
    }

    public class NotificationPageVM
    {
        public List<NotificationVM> Items { get; set; } = new();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int Total { get; set; }
        public int UnreadCount { get; set; }
        public int TotalPages => Total == 0 ? 1 : (int)Math.Ceiling(Total / (double)PageSize);
    }
}
