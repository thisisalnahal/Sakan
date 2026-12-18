using System.Net;

namespace Sakan.BLL.Helper
{
    internal static class EmailTemplates
    {
        public static string VerificationCode(string name) => CodeEmail(
            name,
            "Verify your email",
            "Use the code below to verify your email address and finish creating your Sakan account.");

        public static string PasswordResetCode(string name) => CodeEmail(
            name,
            "Reset your password",
            "We received a request to reset your Sakan password. Use the code below to continue.");

        private static string CodeEmail(string name, string title, string intro)
        {
            // The code is injected by the caller via {CODE} replacement so templates stay code-free.
            var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(name) ? "there" : name);

            return $@"
<div style=""font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#222"">
  <h2 style=""margin:0 0 16px"">{title}</h2>
  <p>Hi {safeName},</p>
  <p>{intro}</p>
  <p style=""font-size:32px;font-weight:700;letter-spacing:8px;background:#f3f3f3;border-radius:8px;padding:16px;text-align:center"">{{CODE}}</p>
  <p>This code expires in 10 minutes. If you didn't request it, you can safely ignore this email.</p>
  <p style=""color:#888;font-size:12px"">Sakan</p>
</div>";
        }

        public static string Fill(string template, string code) => template.Replace("{CODE}", code);
    }
}
