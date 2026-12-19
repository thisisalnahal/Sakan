using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.DataBase;

namespace Sakan.DAL.Seeders
{
    // Lead only. Runs every module seeder in dependency order. Each seeder must be safe to run many times.
    public static class DemoDataSeeder
    {
        public static void Run(IServiceProvider sp)
        {
            using var scope = sp.CreateScope();
            var services = scope.ServiceProvider;

            // M1 first: the other seeders need host1, host2 and guest1..guest3.
            AccountsSeeder.Run(services);

            var db = services.GetRequiredService<ApplicationDbContext>();

            Console.WriteLine("listings before: " + db.Listings.Count());

            // Old demo data from the first seed would make every seeder below skip.
            LegacyDemoReset.Run(db);

            Console.WriteLine("listings after reset: " + db.Listings.Count());

            // ----- M2 -----
            PropertiesSeeder.Run(db);

            // ----- M3 -----
            BookingsSeeder.Run(db);

            // ----- Wishlist (favorites) -----
            WishlistSeeder.Run(db);

            // ----- M4 -----
            FinanceSeeder.Run(db);

            // ----- M5 -----
            TrustSeeder.Run(db);

            Console.WriteLine("listings at the end: " + db.Listings.Count());
        }
    }
}
