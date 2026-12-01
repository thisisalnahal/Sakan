using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.DataBase;

namespace Sakan.DAL.Seeders
{
    // Lead only. Runs every module seeder in dependency order. Each seeder must be safe to run many times.
    internal static class DemoDataSeeder
    {
        public static void Run(IServiceProvider sp)
        {
            // M1 first: the other seeders need host1, host2 and guest1..guest3.
            AccountsSeeder.Run(sp);

            var db = sp.GetRequiredService<ApplicationDbContext>();

            // ----- M2 -----
            // PropertiesSeeder.Run(db);

            // ----- M3 -----
            // BookingsSeeder.Run(db);

            // ----- M4 -----
            // FinanceSeeder.Run(db);

            // ----- M5 -----
            // TrustSeeder.Run(db);
        }
    }
}
