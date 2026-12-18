namespace Sakan.BLL.Options
{
    // Bound from the "Email" section of appsettings / user-secrets.
    // For Gmail: Host = smtp.gmail.com, Port = 587, and Password must be a Google "App Password"
    // (Google Account > Security > 2-Step Verification > App passwords), NOT your normal password.
    public sealed class EmailOptions
    {
        public const string SectionName = "Email";

        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // Gmail only allows the authenticated account (or a verified alias) as sender.
        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "Sakan";
    }
}
