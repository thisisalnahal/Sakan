using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Enums.Property;
using System.Text.Json;

namespace Sakan.DAL.Seeders
{
    // Owner: M3. Demo listings, prices, images, bookings, status history and availability blocks.
    // Safe to run many times: it does nothing if listings, bookings or blocks already exist.
    // Needs M2 data first (rental units and cancellation policies) and M1 users (host1, guest1..3).
    internal static class BookingsSeeder
    {
        public static void Run(ApplicationDbContext db)
        {
            var context = db;

            // Idempotent: never seed twice
            if (context.Listings.Any() || context.Bookings.Any() || context.AvailabilityBlocks.Any())
                return;

            var unitIds = context.RentalUnits.Select(u => u.Id).OrderBy(id => id).ToList();
            var policyIds = context.CancellationPolicies.Select(p => p.Id).OrderBy(id => id).ToList();
            if (!unitIds.Any() || !policyIds.Any())
                return;

            var users = context.Users.OrderBy(u => u.Email).ToList();
            var hostUser = users.FirstOrDefault(u => u.Email == "host1@sakan.local") ?? users.FirstOrDefault();
            var guests = users.Where(u => u.Email != null && u.Email.StartsWith("guest")).ToList();
            if (!guests.Any())
                guests = users.Take(1).ToList();
            if (hostUser == null || !guests.Any())
                return;

            // Who owns each unit and which gender rule applies, to keep the demo data realistic.
            var unitInfo = context.RentalUnits
                .Join(context.Properties, u => u.PropertyId, p => p.Id,
                    (u, p) => new { UnitId = u.Id, p.HostId, p.GenderPreference })
                .ToDictionary(x => x.UnitId, x => (HostId: x.HostId, Preference: x.GenderPreference));

            var now = DateTime.UtcNow;
            var today = now.Date;

            DateTime At(int dayOffset, int hour) => today.AddDays(dayOffset).AddHours(hour);

            string HostOf(Listing listing) =>
                unitInfo.TryGetValue(listing.RentalUnitId, out var info) ? info.HostId : hostUser.Id;

            ApplicationUser GuestFor(Listing listing, int guestIndex)
            {
                var preference = unitInfo.TryGetValue(listing.RentalUnitId, out var info) ? info.Preference : null;

                // A gendered unit needs a verified guest of the matching gender (Mariam is the verified one).
                var allowed = guests.Where(g =>
                    preference == null
                    || (g.IdentityVerifiedAt != null
                        && ((preference == GenderPreference.FemaleOnly && g.Gender == Gender.Female)
                            || (preference == GenderPreference.MaleOnly && g.Gender == Gender.Male)))).ToList();

                if (!allowed.Any())
                    allowed = guests;

                return allowed[guestIndex % allowed.Count];
            }

            // ----- Listings (one per unit; last = Suspended, one before it = Draft) -----
            var listings = new List<Listing>();
            for (int i = 0; i < unitIds.Count; i++)
            {
                var status = ListingStatus.Published;
                if (unitIds.Count >= 2 && i == unitIds.Count - 1)
                    status = ListingStatus.Suspended;
                else if (unitIds.Count >= 3 && i == unitIds.Count - 2)
                    status = ListingStatus.Draft;

                listings.Add(new Listing
                {
                    RentalUnitId = unitIds[i],
                    CancellationPolicyId = policyIds[i % policyIds.Count],
                    Title = $"Sample Listing {i + 1}",
                    Description = $"Seed description for listing {i + 1}",
                    Currency = "EGP",
                    SecurityDepositAmount = 500m,
                    MinStayDays = 1,
                    MaxStayDays = 90,
                    CheckInTime = new TimeOnly(14, 0),
                    CheckOutTime = new TimeOnly(12, 0),
                    RequiresHostApproval = i % 2 == 0,
                    Status = status,
                    CreatedAt = now.AddDays(-30 + i),
                    PublishedAt = status == ListingStatus.Draft ? null : now.AddDays(-28 + i),
                    UpdatedAt = now,
                    Prices = new List<ListingPrice>
                    {
                        new ListingPrice { PricingPeriod = PricingPeriod.Daily, Price = 400m + 100m * i },
                        new ListingPrice { PricingPeriod = PricingPeriod.Monthly, Price = 8000m + 1500m * i }
                    },
                    Images = new List<ListingImage>
                    {
                        new ListingImage { StorageKey = "seed/room-1.jpg", DisplayOrder = 1, IsPrimary = true },
                        new ListingImage { StorageKey = "seed/room-2.jpg", DisplayOrder = 2, IsPrimary = false }
                    }
                });
            }

            var published = listings.Where(l => l.Status == ListingStatus.Published).ToList();
            if (!published.Any())
                return;

            // ----- Helpers -----
            Booking NewBooking(Listing listing, int guestIndex, BookingStatus status,
                DateTime checkIn, DateTime checkOut, bool hostApproval, DateTime createdAt)
            {
                var guest = GuestFor(listing, guestIndex);
                var nights = Math.Max(1, (int)Math.Ceiling((checkOut - checkIn).TotalDays));
                var dailyPrice = listing.Prices.First(p => p.PricingPeriod == PricingPeriod.Daily).Price;
                var rental = dailyPrice * nights;

                return new Booking
                {
                    Listing = listing,
                    GuestId = guest.Id,
                    CancellationPolicyId = listing.CancellationPolicyId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    NumberOfGuests = 1,
                    PricingBreakdown = JsonSerializer.Serialize(new[]
                    {
                        new { period = "Daily", count = nights, unitPrice = dailyPrice, amount = rental }
                    }),
                    RentalAmount = rental,
                    SecurityDepositAmount = listing.SecurityDepositAmount,
                    // TotalAmount is a computed column in the database, so it is not set here
                    CommissionRate = 0.10m,
                    Currency = listing.Currency,
                    Status = status,
                    HostApprovalRequired = hostApproval,
                    CreatedAt = createdAt
                };
            }

            void AddHistory(Booking booking, BookingStatus? oldStatus, BookingStatus newStatus,
                DateTime at, string? byUserId, string? reason)
            {
                booking.StatusHistory.Add(new BookingStatusHistory
                {
                    OldStatus = oldStatus,
                    NewStatus = newStatus,
                    ChangedById = byUserId,
                    Reason = reason,
                    ChangedAt = at
                });
            }

            void SetWindows(Booking booking)
            {
                booking.IssueWindowEndsAt = booking.CheckIn.AddHours(24);
                booking.DamageWindowEndsAt = booking.CheckOut.AddHours(48);
            }

            Listing Pick(int index) => published[index % published.Count];

            // ----- Bookings -----
            var bookings = new List<Booking>();

            // 1) Pending, 24h deadline still in the future
            var b1 = NewBooking(Pick(0), 0, BookingStatus.Pending, At(20, 14), At(23, 12), true, now.AddHours(-6));
            b1.ExpiresAt = b1.CreatedAt.AddHours(24);
            AddHistory(b1, null, BookingStatus.Pending, b1.CreatedAt, b1.GuestId, "Booking requested");
            bookings.Add(b1);

            // 2) Confirmed (host approved)
            var b2 = NewBooking(Pick(1), 1, BookingStatus.Confirmed, At(10, 14), At(14, 12), true, now.AddDays(-3));
            b2.ConfirmedAt = b2.CreatedAt.AddHours(5);
            SetWindows(b2);
            AddHistory(b2, null, BookingStatus.Pending, b2.CreatedAt, b2.GuestId, "Booking requested");
            AddHistory(b2, BookingStatus.Pending, BookingStatus.Confirmed, b2.ConfirmedAt.Value, HostOf(b2.Listing), "Host approved");
            bookings.Add(b2);

            // 3) Confirmed (auto accepted)
            var b3 = NewBooking(Pick(2), 2, BookingStatus.Confirmed, At(30, 14), At(37, 12), false, now.AddDays(-1));
            b3.ConfirmedAt = b3.CreatedAt;
            SetWindows(b3);
            AddHistory(b3, null, BookingStatus.Pending, b3.CreatedAt, b3.GuestId, "Booking requested");
            AddHistory(b3, BookingStatus.Pending, BookingStatus.Confirmed, b3.CreatedAt, null, "Auto accepted");
            bookings.Add(b3);

            // 4) CheckedIn, the 24h issue window is still open
            var b4CheckIn = now.AddHours(-6);
            var b4 = NewBooking(Pick(0), 0, BookingStatus.CheckedIn, b4CheckIn, At(4, 12), false, now.AddDays(-6));
            b4.ConfirmedAt = b4.CreatedAt;
            SetWindows(b4);
            AddHistory(b4, null, BookingStatus.Pending, b4.CreatedAt, b4.GuestId, "Booking requested");
            AddHistory(b4, BookingStatus.Pending, BookingStatus.Confirmed, b4.CreatedAt, null, "Auto accepted");
            AddHistory(b4, BookingStatus.Confirmed, BookingStatus.CheckedIn, b4CheckIn, null, "Guest checked in");
            bookings.Add(b4);

            // 5) Completed, the 48h damage window is still open
            var b5CheckOut = now.AddHours(-12);
            var b5 = NewBooking(Pick(1), 1, BookingStatus.Completed, b5CheckOut.AddDays(-4), b5CheckOut, false, b5CheckOut.AddDays(-14));
            b5.ConfirmedAt = b5.CreatedAt;
            SetWindows(b5);
            AddHistory(b5, null, BookingStatus.Pending, b5.CreatedAt, b5.GuestId, "Booking requested");
            AddHistory(b5, BookingStatus.Pending, BookingStatus.Confirmed, b5.CreatedAt, null, "Auto accepted");
            AddHistory(b5, BookingStatus.Confirmed, BookingStatus.CheckedIn, b5.CheckIn, null, "Guest checked in");
            AddHistory(b5, BookingStatus.CheckedIn, BookingStatus.Completed, b5.CheckOut, null, "Stay completed");
            bookings.Add(b5);

            // 6) Completed long ago (both windows closed)
            var b6 = NewBooking(Pick(2), 2, BookingStatus.Completed, At(-25, 14), At(-20, 12), false, At(-40, 10));
            b6.ConfirmedAt = b6.CreatedAt;
            SetWindows(b6);
            AddHistory(b6, null, BookingStatus.Pending, b6.CreatedAt, b6.GuestId, "Booking requested");
            AddHistory(b6, BookingStatus.Pending, BookingStatus.Confirmed, b6.CreatedAt, null, "Auto accepted");
            AddHistory(b6, BookingStatus.Confirmed, BookingStatus.CheckedIn, b6.CheckIn, null, "Guest checked in");
            AddHistory(b6, BookingStatus.CheckedIn, BookingStatus.Completed, b6.CheckOut, null, "Stay completed");
            bookings.Add(b6);

            // 7) Cancelled by the guest
            var b7 = NewBooking(Pick(1), 0, BookingStatus.Cancelled, At(15, 14), At(18, 12), true, now.AddDays(-4));
            b7.ConfirmedAt = b7.CreatedAt.AddHours(2);
            b7.CancelledById = b7.GuestId;
            b7.CancelledAt = now.AddDays(-2);
            AddHistory(b7, null, BookingStatus.Pending, b7.CreatedAt, b7.GuestId, "Booking requested");
            AddHistory(b7, BookingStatus.Pending, BookingStatus.Confirmed, b7.ConfirmedAt.Value, HostOf(b7.Listing), "Host approved");
            AddHistory(b7, BookingStatus.Confirmed, BookingStatus.Cancelled, b7.CancelledAt.Value, b7.GuestId, "Cancelled by guest");
            bookings.Add(b7);

            // 8) Cancelled by the host (also gets a HostCancellation block below)
            var b8 = NewBooking(Pick(2), 1, BookingStatus.Cancelled, At(5, 14), At(8, 12), true, now.AddDays(-6));
            b8.ConfirmedAt = b8.CreatedAt.AddHours(3);
            b8.CancelledById = HostOf(b8.Listing);
            b8.CancelledAt = now.AddDays(-1);
            AddHistory(b8, null, BookingStatus.Pending, b8.CreatedAt, b8.GuestId, "Booking requested");
            AddHistory(b8, BookingStatus.Pending, BookingStatus.Confirmed, b8.ConfirmedAt.Value, HostOf(b8.Listing), "Host approved");
            AddHistory(b8, BookingStatus.Confirmed, BookingStatus.Cancelled, b8.CancelledAt.Value, HostOf(b8.Listing), "Cancelled by host");
            bookings.Add(b8);

            // 9) Rejected by the host
            var b9 = NewBooking(Pick(0), 2, BookingStatus.Rejected, At(12, 14), At(14, 12), true, now.AddDays(-2));
            AddHistory(b9, null, BookingStatus.Pending, b9.CreatedAt, b9.GuestId, "Booking requested");
            AddHistory(b9, BookingStatus.Pending, BookingStatus.Rejected, b9.CreatedAt.AddHours(4), HostOf(b9.Listing), "Host rejected the request");
            bookings.Add(b9);

            // 10) Expired (no host response within 24 hours)
            var b10 = NewBooking(Pick(2), 0, BookingStatus.Expired, At(2, 14), At(4, 12), true, now.AddDays(-3));
            b10.ExpiresAt = b10.CreatedAt.AddHours(24);
            AddHistory(b10, null, BookingStatus.Pending, b10.CreatedAt, b10.GuestId, "Booking requested");
            AddHistory(b10, BookingStatus.Pending, BookingStatus.Expired, b10.ExpiresAt.Value, null, "No host response within 24 hours");
            bookings.Add(b10);

            // ----- Availability blocks -----
            var blocks = new List<AvailabilityBlock>
            {
                new AvailabilityBlock
                {
                    RentalUnitId = Pick(0).RentalUnitId,
                    StartDate = At(40, 0),
                    EndDate = At(43, 0),
                    BlockType = BlockType.Maintenance,
                    Reason = "Seed: scheduled maintenance",
                    CreatedAt = now
                },
                new AvailabilityBlock
                {
                    RentalUnitId = b8.Listing.RentalUnitId,
                    Booking = b8,
                    StartDate = b8.CheckIn,
                    EndDate = b8.CheckOut,
                    BlockType = BlockType.HostCancellation,
                    Reason = "Seed: host cancelled the booking",
                    CreatedAt = b8.CancelledAt ?? now
                }
            };

            context.Listings.AddRange(listings);
            context.Bookings.AddRange(bookings);
            context.AvailabilityBlocks.AddRange(blocks);
            context.SaveChanges();
        }
    }
}