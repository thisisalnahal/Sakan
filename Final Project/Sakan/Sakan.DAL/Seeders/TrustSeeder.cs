using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Dispute;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Seeders
{
    // Owner: M5. Demo disputes (with evidence), conversations, messages and reviews.
    // Safe to run many times: it does nothing if any of this data already exists.
    // Needs the M3 bookings (and the M4 finance data, to hold the payout of an open dispute).
    internal static class TrustSeeder
    {
        public static void Run(ApplicationDbContext db)
        {
            if (db.Set<Dispute>().Any() || db.Set<DisputeEvidence>().Any()
                || db.Set<Conversation>().Any() || db.Set<Message>().Any()
                || db.Set<UserReview>().Any() || db.Set<ListingReview>().Any())
                return;

            var bookings = db.Bookings.OrderBy(b => b.Id).ToList();
            if (!bookings.Any())
                return;

            // Booking -> host of its property (Booking > Listing > RentalUnit > Property)
            var hostByBooking = (from b in db.Bookings
                                 join l in db.Listings on b.ListingId equals l.Id
                                 join u in db.RentalUnits on l.RentalUnitId equals u.Id
                                 join p in db.Properties on u.PropertyId equals p.Id
                                 select new { BookingId = b.Id, p.HostId })
                                .ToDictionary(x => x.BookingId, x => x.HostId);

            var now = DateTime.UtcNow;

            SeedDisputes(db, bookings, hostByBooking, now);
            SeedConversations(db, bookings, hostByBooking);
            SeedReviews(db, bookings, hostByBooking, now);

            db.SaveChanges();
        }

        // Only two disputes are seeded (Open and UnderReview).
        // The Resolved and Rejected ones are created live by the admin from the Resolve screen,
        // so the ledger always stays balanced.
        private static void SeedDisputes(ApplicationDbContext db, List<Booking> bookings,
            Dictionary<int, string> hostByBooking, DateTime now)
        {
            // 1) Open check-in issue: the booking that is checked in, with the 24h issue window still open.
            var checkedIn = bookings.FirstOrDefault(b => b.Status == BookingStatus.CheckedIn
                                                         && b.IssueWindowEndsAt != null
                                                         && b.IssueWindowEndsAt > now);
            if (checkedIn != null)
            {
                var created = now.AddHours(-3);

                db.Set<Dispute>().Add(new Dispute
                {
                    BookingId = checkedIn.Id,
                    DisputeType = DisputeType.CheckInIssue,
                    ReportedById = checkedIn.GuestId,
                    Category = DisputeCategory.MissingAmenity,
                    Description = "The listing says Wi-Fi is included, but there is no internet in the apartment.",
                    Status = DisputeStatus.Open,
                    CreatedAt = created,
                    Evidences = new List<DisputeEvidence>
                    {
                        Evidence(checkedIn.GuestId, "seed/evidence-1.jpg", "router-no-signal.jpg", created)
                    }
                });

                // An open check-in dispute holds the rental payout.
                var payout = db.Set<HostPayout>().FirstOrDefault(p => p.BookingId == checkedIn.Id
                                                                      && p.PayoutType == PayoutType.RentalRelease
                                                                      && p.Status == PayoutStatus.Pending);
                if (payout != null)
                    payout.Status = PayoutStatus.OnHold;
            }

            // 2) Damage claim under review: a completed booking whose 48h damage window is still open.
            var completed = bookings.FirstOrDefault(b => b.Status == BookingStatus.Completed
                                                         && b.DamageWindowEndsAt != null
                                                         && b.DamageWindowEndsAt > now
                                                         && b.SecurityDepositAmount > 0);
            if (completed != null && hostByBooking.TryGetValue(completed.Id, out var hostId))
            {
                var created = now.AddHours(-2);
                var claimed = Math.Min(300m, completed.SecurityDepositAmount);

                db.Set<Dispute>().Add(new Dispute
                {
                    BookingId = completed.Id,
                    DisputeType = DisputeType.DamageClaim,
                    ReportedById = hostId,
                    Category = DisputeCategory.Damage,
                    Description = "A scratch on the dining table and a broken chair leg were found after check-out.",
                    ClaimedAmount = claimed,
                    CounterpartyResponse = "The scratch was already there when I arrived. I have a photo from check-in.",
                    RespondedAt = now.AddHours(-1),
                    Status = DisputeStatus.UnderReview,
                    CreatedAt = created,
                    Evidences = new List<DisputeEvidence>
                    {
                        Evidence(hostId, "seed/evidence-1.jpg", "damaged-table.jpg", created),
                        Evidence(hostId, "seed/evidence-2.jpg", "broken-chair.jpg", created),
                        Evidence(completed.GuestId, "seed/evidence-2.jpg", "check-in-photo.jpg", now.AddHours(-1))
                    }
                });
            }
        }

        // Conversations exist for every booking that was confirmed at some point and was not cancelled.
        private static void SeedConversations(ApplicationDbContext db, List<Booking> bookings,
            Dictionary<int, string> hostByBooking)
        {
            var active = bookings.Where(b => b.Status == BookingStatus.Confirmed
                                             || b.Status == BookingStatus.CheckedIn
                                             || b.Status == BookingStatus.Completed);

            foreach (var b in active)
            {
                if (!hostByBooking.TryGetValue(b.Id, out var hostId))
                    continue;

                var start = b.ConfirmedAt ?? b.CreatedAt;
                var seen = b.Status == BookingStatus.Completed;   // old conversations are fully read

                db.Set<Conversation>().Add(new Conversation
                {
                    BookingId = b.Id,
                    CreatedAt = start,
                    Messages = new List<Message>
                    {
                        Message(b.GuestId, "Hi! I just booked your place. Is early check-in possible?", start.AddMinutes(10), true),
                        Message(hostId, "Welcome! Yes, I will confirm the exact time a day before.", start.AddHours(1), true),
                        Message(hostId, "Check-in instructions: the key is with the doorman. Please call me when you arrive.", start.AddHours(2), true),
                        Message(b.GuestId, "Thank you, see you soon.", start.AddHours(3), seen)
                    }
                });
            }
        }

        // Reviews exist only for completed bookings.
        private static void SeedReviews(ApplicationDbContext db, List<Booking> bookings,
            Dictionary<int, string> hostByBooking, DateTime now)
        {
            var completed = bookings.Where(b => b.Status == BookingStatus.Completed).ToList();

            var guestToHost = new[] { (Rating: 5, Comment: "Very clean place and a helpful host."),
                                      (Rating: 4, Comment: "Nice stay, the Wi-Fi was a little slow.") };
            var listing = new[] { (Rating: 4, Comment: "Exactly like the photos, good location."),
                                  (Rating: 5, Comment: "Comfortable room, would book again.") };

            for (int i = 0; i < completed.Count; i++)
            {
                var b = completed[i];
                if (!hostByBooking.TryGetValue(b.Id, out var hostId))
                    continue;

                var g = guestToHost[i % guestToHost.Length];
                var l = listing[i % listing.Length];

                db.Set<UserReview>().Add(new UserReview
                {
                    BookingId = b.Id,
                    ReviewerId = b.GuestId,
                    RevieweeId = hostId,
                    Rating = g.Rating,
                    Comment = g.Comment,
                    CreatedAt = b.CheckOut.AddHours(5)
                });

                db.Set<ListingReview>().Add(new ListingReview
                {
                    BookingId = b.Id,
                    Rating = l.Rating,
                    Comment = l.Comment,
                    CreatedAt = b.CheckOut.AddHours(5)
                });

                // The host reviews the guest only after a day, so the most recent stay has no host review yet.
                if (b.CheckOut < now.AddDays(-1))
                {
                    db.Set<UserReview>().Add(new UserReview
                    {
                        BookingId = b.Id,
                        ReviewerId = hostId,
                        RevieweeId = b.GuestId,
                        Rating = 5,
                        Comment = "Respectful guest, left the place tidy.",
                        CreatedAt = b.CheckOut.AddDays(1)
                    });
                }
            }
        }

        private static DisputeEvidence Evidence(string uploadedById, string storageKey, string fileName, DateTime at)
        {
            return new DisputeEvidence
            {
                UploadedById = uploadedById,
                StorageKey = storageKey,
                FileName = fileName,
                ContentType = "image/jpeg",
                FileSizeBytes = 250_000,
                UploadedAt = at
            };
        }

        private static Message Message(string senderId, string content, DateTime sentAt, bool isRead)
        {
            return new Message
            {
                SenderId = senderId,
                Content = content,
                SentAt = sentAt,
                IsRead = isRead
            };
        }
    }
}