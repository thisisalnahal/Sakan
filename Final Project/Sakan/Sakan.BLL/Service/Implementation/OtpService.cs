using Microsoft.AspNetCore.Identity;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Sakan.BLL.Service.Implementation
{
    // Stores "hash|expiresAt|attempts|sentAt" per (user, purpose) in Identity's AspNetUserTokens table,
    // so no migration is needed and codes survive app restarts.
    internal class OtpService : IOtpService
    {
        private const string Provider = "Sakan.Otp";
        private const int MaxAttempts = 5;
        private const int ResendCooldownSeconds = 60;
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

        private readonly UserManager<ApplicationUser> _userManager;

        public OtpService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<(string? Code, int WaitSeconds)> IssueAsync(ApplicationUser user, string purpose)
        {
            var now = DateTimeOffset.UtcNow;

            var existing = await ReadAsync(user, purpose);
            if (existing != null)
            {
                var wait = (int)Math.Ceiling((existing.SentAt.AddSeconds(ResendCooldownSeconds) - now).TotalSeconds);
                if (wait > 0)
                    return (null, wait);
            }

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);

            await WriteAsync(user, purpose, new Entry(Hash(user, purpose, code), now.Add(Lifetime), 0, now));
            return (code, 0);
        }

        public async Task<OtpResult> VerifyAsync(ApplicationUser user, string purpose, string code, bool consume)
        {
            var entry = await ReadAsync(user, purpose);
            if (entry == null)
                return OtpResult.NotFound;

            if (DateTimeOffset.UtcNow > entry.ExpiresAt)
            {
                await RevokeAsync(user, purpose);
                return OtpResult.Expired;
            }

            var supplied = Hash(user, purpose, (code ?? string.Empty).Trim());
            var matches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(entry.Hash),
                Encoding.UTF8.GetBytes(supplied));

            if (matches)
            {
                if (consume)
                    await RevokeAsync(user, purpose);
                return OtpResult.Valid;
            }

            var attempts = entry.Attempts + 1;
            if (attempts >= MaxAttempts)
            {
                await RevokeAsync(user, purpose);
                return OtpResult.TooManyAttempts;
            }

            await WriteAsync(user, purpose, entry with { Attempts = attempts });
            return OtpResult.Invalid;
        }

        public async Task RevokeAsync(ApplicationUser user, string purpose)
        {
            await _userManager.RemoveAuthenticationTokenAsync(user, Provider, purpose);
        }

        private sealed record Entry(string Hash, DateTimeOffset ExpiresAt, int Attempts, DateTimeOffset SentAt);

        private async Task<Entry?> ReadAsync(ApplicationUser user, string purpose)
        {
            var raw = await _userManager.GetAuthenticationTokenAsync(user, Provider, purpose);
            if (string.IsNullOrEmpty(raw))
                return null;

            var parts = raw.Split('|');
            if (parts.Length != 4
                || !long.TryParse(parts[1], out var expires)
                || !int.TryParse(parts[2], out var attempts)
                || !long.TryParse(parts[3], out var sent))
                return null;

            return new Entry(parts[0], DateTimeOffset.FromUnixTimeSeconds(expires), attempts, DateTimeOffset.FromUnixTimeSeconds(sent));
        }

        private async Task WriteAsync(ApplicationUser user, string purpose, Entry entry)
        {
            var payload = string.Join('|',
                entry.Hash,
                entry.ExpiresAt.ToUnixTimeSeconds(),
                entry.Attempts,
                entry.SentAt.ToUnixTimeSeconds());

            var result = await _userManager.SetAuthenticationTokenAsync(user, Provider, purpose, payload);
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not store the verification code.");
        }

        private static string Hash(ApplicationUser user, string purpose, string code)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{user.Id}:{purpose}:{code}"));
            return Convert.ToHexString(bytes);
        }
    }
}
