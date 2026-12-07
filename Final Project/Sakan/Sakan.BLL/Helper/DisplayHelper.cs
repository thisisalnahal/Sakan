using System.Text.RegularExpressions;

namespace Sakan.BLL.Helper
{
    public static class DisplayHelper
    {
        // "Omar Hassan" -> "OH", "Admin" -> "A", "admin@sakan.local" -> "A"
        public static string Initials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "?";

            name = name.Trim();
            if (name.Contains('@'))
                return name.Substring(0, 1).ToUpperInvariant();

            var letters = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(part => char.IsLetterOrDigit(part[0]))
                .Take(2)
                .Select(part => char.ToUpperInvariant(part[0]));

            var result = string.Concat(letters);
            return result.Length == 0 ? name.Substring(0, 1).ToUpperInvariant() : result;
        }

        // "UnderReview" -> "Under review", "PartiallyCaptured" -> "Partially captured"
        public static string HumanizeStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return "-";

            var spaced = Regex.Replace(status.Trim(), "(?<=[a-z])(?=[A-Z])", " ");
            return char.ToUpperInvariant(spaced[0]) + spaced.Substring(1).ToLowerInvariant();
        }
    }
}
