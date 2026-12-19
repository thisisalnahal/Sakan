using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;

namespace Sakan.DAL.Seeders
{
    // The very first version of the demo seed created nine listings titled "Sample Listing 1..9".
    // A database that still holds that old demo data would defeat every seeder below it: each one
    // returns early when its table already has rows, so the real places, photos and prices would
    // never appear, and dropping the wrong database would look exactly like a broken seeder.
    //
    // This clears that old demo data whenever any listing still carries the old title. Everything
    // happens in one transaction, so a failure rolls back and the app starts against the old data
    // instead of a half-cleared database. Users, roles and accounts are never deleted.
    internal static class LegacyDemoReset
    {
        private const string LegacyTitlePrefix = "Sample Listing";

        public static void Run(ApplicationDbContext db)
        {
            var listingCount = db.Listings.Count();
            if (listingCount == 0)
            {
                Console.WriteLine("LegacyDemoReset: no listings, nothing to do.");
                return;
            }

            var legacyCount = db.Listings.Count(l => l.Title.StartsWith(LegacyTitlePrefix));
            Console.WriteLine("LegacyDemoReset: " + listingCount + " listings, " + legacyCount + " old demo ones.");

            if (legacyCount == 0)
            {
                Console.WriteLine("LegacyDemoReset: no old demo listings, leaving everything alone.");
                return;
            }

            using var transaction = db.Database.BeginTransaction();
            try
            {
                // Children before parents, in the order the foreign keys allow.
                db.DisputeEvidences.ExecuteDelete();
                db.FinancialTransactions.ExecuteDelete();
                db.BookingInstallments.ExecuteDelete();
                db.HostPenaltyDeductions.ExecuteDelete();
                db.HostPenalties.ExecuteDelete();
                db.HostPayouts.ExecuteDelete();
                db.PaymentAuthorizations.ExecuteDelete();
                db.SecurityDeposits.ExecuteDelete();
                db.BookingStatusHistories.ExecuteDelete();
                db.Messages.ExecuteDelete();
                db.Conversations.ExecuteDelete();
                db.ListingReviews.ExecuteDelete();
                db.UserReviews.ExecuteDelete();
                db.DisputeResolutions.ExecuteDelete();
                db.Disputes.ExecuteDelete();
                db.AvailabilityBlocks.ExecuteDelete();
                db.Bookings.ExecuteDelete();

                db.Favorites.ExecuteDelete();
                db.Wishlists.ExecuteDelete();
                db.ListingImages.ExecuteDelete();
                db.ListingPrices.ExecuteDelete();
                db.Listings.ExecuteDelete();

                db.SharedSpaces.ExecuteDelete();
                db.UnitAmenities.ExecuteDelete();
                db.PropertyAmenities.ExecuteDelete();
                db.PropertyAddresses.ExecuteDelete();
                db.RentalUnits.ExecuteDelete();
                db.Properties.ExecuteDelete();
                db.Amenities.ExecuteDelete();
                db.CancellationPolicyRules.ExecuteDelete();
                db.CancellationPolicies.ExecuteDelete();

                transaction.Commit();
                Console.WriteLine("LegacyDemoReset: cleared the old demo data.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Console.WriteLine("LegacyDemoReset FAILED: " + ex.Message);
                Console.WriteLine(ex.ToString());
            }
        }
    }
}
