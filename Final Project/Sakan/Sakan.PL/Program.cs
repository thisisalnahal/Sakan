using Sakan.DAL;
using Sakan.BLL;
using Sakan.BLL.Options;
using Sakan.PL.Services;
using Sakan.PL.Hubs;
using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Sakan.PL
{
    public static class SakanDiagnostics
    {
        private static string LogPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "sakan-log.txt");

        public static void Reset()
        {
            try { File.WriteAllText(LogPath, "Sakan log " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine); }
            catch { }
        }

        public static void Log(string message)
        {
            try { File.AppendAllText(LogPath, message + Environment.NewLine); }
            catch { }
            Console.WriteLine(message);
        }
    }

    public class Program
    {
        public static void Main(string[] args)
        {
            SakanDiagnostics.Reset();

            var builder = WebApplication.CreateBuilder(args);

            // Per-developer overrides (git-ignored), e.g. a different connection string.
            //builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<Sakan.BLL.Service.Abstraction.INotificationPublisher, SignalRNotificationPublisher>();
            builder.Services.AddSingleton<Sakan.BLL.Service.Abstraction.IChatEventPublisher, SignalRChatPublisher>();
            builder.Services.AddDataAccess(builder.Configuration);   // DbContext + Identity + repositories
            builder.Services.AddBusinessLogic();                  // BLL services
            builder.Services.Configure<PlatformOptions>(builder.Configuration.GetSection(PlatformOptions.SectionName));
            builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
            builder.Services.Configure<MapOptions>(builder.Configuration.GetSection(MapOptions.SectionName));
            builder.Services.AddHostedService<MaintenanceHostedService>();

            builder.Services.AddAntiforgery(options =>
            {
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                SakanDiagnostics.Log("connection string: " + (builder.Configuration.GetConnectionString("DefaultConnection") ?? "(null)"));

                try
                {
                    app.Services.InitializeDatabase();   // apply migrations + seed roles and admin
                    SakanDiagnostics.Log("InitializeDatabase: ok");
                }
                catch (Exception ex)
                {
                    SakanDiagnostics.Log("InitializeDatabase FAILED: " + ex);
                }

                try
                {
                    Sakan.DAL.Seeders.DemoDataSeeder.Run(app.Services);
                    SakanDiagnostics.Log("DemoDataSeeder: ok");
                }
                catch (Exception ex)
                {
                    SakanDiagnostics.Log("DemoDataSeeder FAILED: " + ex);
                }
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }



            app.UseHttpsRedirection();

            // One culture for every request, so decimals such as map coordinates (30.044419) bind
            // the same way whatever the server's or the browser's regional settings are.
            var appCulture = new CultureInfo("en-US");
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(appCulture),
                SupportedCultures = new List<CultureInfo> { appCulture },
                SupportedUICultures = new List<CultureInfo> { appCulture }
            });

            app.UseRouting();

            app.UseAuthentication();   // must come before UseAuthorization
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapHub<ChatHub>("/chatHub");
            app.MapHub<NotificationHub>("/notificationHub");

            app.Run();
        }
    }
}
