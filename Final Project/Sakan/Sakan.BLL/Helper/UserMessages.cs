using Microsoft.Extensions.Logging;

namespace Sakan.BLL.Helper
{
    /// <summary>
    /// Decides what a visitor is allowed to read. A screen shows one plain sentence; the
    /// detail that used to leak into it (exception text, SQL errors, connection strings)
    /// goes to the logger instead.
    /// </summary>
    public static class UserMessages
    {
        public const string GenericError =
            "Something went wrong. Please try again, and contact support if it keeps happening.";

        // Wording that only ever comes out of a framework exception, never out of our own code.
        private static readonly string[] TechnicalMarkers =
        {
            "exception", " has not been initialized", "object reference not set",
            "stack trace", "stacktrace", "inner exception",
            "at sakan.dal", "at sakan.bll", "at sakan.pl",
            "microsoft.entityframeworkcore", "microsoft.data.sqlclient", "system.data.sqlclient",
            "dbcontext", "sqlexception", "dbupdateexception", "invalid column name",
            "invalid object name", "login failed for user", "cannot open database",
            "a network-related or instance-specific error", "timeout expired",
            "the connectionstring property", "connection string", "sequence contains no elements"
        };

        /// <summary>
        /// Returns text that is safe to render: the caller's own message when it reads like
        /// something written for a person, otherwise <see cref="GenericError"/>. Anything
        /// suppressed is logged so the real cause is never lost.
        /// </summary>
        public static string ForDisplay(string? message, ILogger? logger, string? context = null)
        {
            if (string.IsNullOrWhiteSpace(message))
                return GenericError;

            var text = message.Trim();
            if (!IsTechnical(text))
                return text;

            logger?.LogWarning(
                "Hid a technical message from a page. Where: {Context}. Message: {Message}",
                context ?? "(unknown)", text);
            return GenericError;
        }

        private static bool IsTechnical(string message)
        {
            var lower = message.ToLowerInvariant();
            foreach (var marker in TechnicalMarkers)
            {
                if (lower.Contains(marker))
                    return true;
            }

            return false;
        }
    }
}
