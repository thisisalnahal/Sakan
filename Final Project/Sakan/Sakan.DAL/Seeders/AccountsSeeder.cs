using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.Constants;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;
using Sakan.DAL.Enums.IdentityVerification;
using Sakan.DAL.Enums.PaymentMethod;

namespace Sakan.DAL.Seeders
{
    // Owner: M1. Demo users, verification requests, payment methods and a few audit entries.
    // Safe to run many times: every part checks first.
    internal static class AccountsSeeder
    {
        private const string DemoPassword = "Demo@12345";

        public static void Run(IServiceProvider sp)
        {
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            SeedUsers(userManager);
            SeedVerificationsAndLogs(userManager, db);
            SeedPaymentMethods(userManager, db);
        }

        private static void SeedUsers(UserManager<ApplicationUser> userManager)
        {
            var demo = new[]
            {
                (Email: "host1@sakan.local", FullName: "Omar Hassan", DisplayName: "Omar H.", Gender: Gender.Male, Role: Roles.Host, Active: true, Verified: false, DaysAgo: 40),
                (Email: "host2@sakan.local", FullName: "Salma Adel", DisplayName: "Salma A.", Gender: Gender.Female, Role: Roles.Host, Active: true, Verified: false, DaysAgo: 35),
                (Email: "guest1@sakan.local", FullName: "Ahmed Samir", DisplayName: "Ahmed S.", Gender: Gender.Male, Role: Roles.Guest, Active: true, Verified: false, DaysAgo: 20),
                (Email: "guest2@sakan.local", FullName: "Mariam Khaled", DisplayName: "Mariam K.", Gender: Gender.Female, Role: Roles.Guest, Active: true, Verified: true, DaysAgo: 18),
                (Email: "guest3@sakan.local", FullName: "Youssef Nabil", DisplayName: "Youssef N.", Gender: Gender.Male, Role: Roles.Guest, Active: true, Verified: false, DaysAgo: 10),
                (Email: "inactive@sakan.local", FullName: "Hana Mostafa", DisplayName: "Hana M.", Gender: Gender.Female, Role: Roles.Guest, Active: false, Verified: false, DaysAgo: 25)
            };

            foreach (var d in demo)
            {
                var existing = userManager.FindByEmailAsync(d.Email).GetAwaiter().GetResult();
                if (existing != null)
                {
                    if (d.Role == Roles.Host)
                    {
                        if (!userManager.IsInRoleAsync(existing, Roles.Guest).GetAwaiter().GetResult())
                            userManager.AddToRoleAsync(existing, Roles.Guest).GetAwaiter().GetResult();

                        if (!userManager.IsInRoleAsync(existing, Roles.Host).GetAwaiter().GetResult())
                            userManager.AddToRoleAsync(existing, Roles.Host).GetAwaiter().GetResult();
                    }
                    continue;
                }

                var user = new ApplicationUser
                {
                    UserName = d.Email,
                    Email = d.Email,
                    EmailConfirmed = true,
                    FullName = d.FullName,
                    DisplayName = d.DisplayName,
                    Gender = d.Gender,
                    IsActive = d.Active,
                    IdentityVerifiedAt = d.Verified ? DateTime.UtcNow.AddDays(-5) : null,
                    CreatedAt = DateTime.UtcNow.AddDays(-d.DaysAgo)
                };

                var created = userManager.CreateAsync(user, DemoPassword).GetAwaiter().GetResult();
                if (created.Succeeded)
                {
                    if (d.Role == Roles.Host)
                        userManager.AddToRoleAsync(user, Roles.Guest).GetAwaiter().GetResult();

                    userManager.AddToRoleAsync(user, d.Role).GetAwaiter().GetResult();
                }
            }
        }

        private static void SeedVerificationsAndLogs(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
        {
            if (db.IdentityVerifications.Any())
                return;

            var admin = userManager.GetUsersInRoleAsync(Roles.Admin).GetAwaiter().GetResult().FirstOrDefault();
            var guest1 = userManager.FindByEmailAsync("guest1@sakan.local").GetAwaiter().GetResult();
            var guest2 = userManager.FindByEmailAsync("guest2@sakan.local").GetAwaiter().GetResult();
            var guest3 = userManager.FindByEmailAsync("guest3@sakan.local").GetAwaiter().GetResult();
            var inactive = userManager.FindByEmailAsync("inactive@sakan.local").GetAwaiter().GetResult();

            if (admin == null || guest1 == null || guest2 == null || guest3 == null || inactive == null)
                return;

            var pending = new IdentityVerification
            {
                UserId = guest1.Id,
                DocumentType = DocumentType.NationalId,
                FrontImageKey = "seed/id-front.jpg",
                BackImageKey = "seed/id-back.jpg",
                Status = Status.Pending,
                SubmittedAt = DateTime.UtcNow.AddHours(-6)
            };

            var approved = new IdentityVerification
            {
                UserId = guest2.Id,
                DocumentType = DocumentType.NationalId,
                FrontImageKey = "seed/id-front.jpg",
                BackImageKey = "seed/id-back.jpg",
                Status = Status.Approved,
                SubmittedAt = DateTime.UtcNow.AddDays(-6),
                ReviewedAt = DateTime.UtcNow.AddDays(-5),
                ReviewedById = admin.Id
            };

            var rejected = new IdentityVerification
            {
                UserId = guest3.Id,
                DocumentType = DocumentType.Passport,
                FrontImageKey = "seed/id-front.jpg",
                BackImageKey = null,
                Status = Status.Rejected,
                SubmittedAt = DateTime.UtcNow.AddDays(-3),
                ReviewedAt = DateTime.UtcNow.AddDays(-2),
                ReviewedById = admin.Id,
                RejectionReason = "Gender mismatch"
            };

            db.IdentityVerifications.AddRange(pending, approved, rejected);
            db.SaveChanges();

            db.AuditLogs.AddRange(
                new AuditLog
                {
                    ActorId = admin.Id,
                    Action = "ApproveVerification",
                    EntityType = "IdentityVerification",
                    EntityId = approved.Id.ToString(),
                    Details = guest2.Email,
                    At = approved.ReviewedAt!.Value
                },
                new AuditLog
                {
                    ActorId = admin.Id,
                    Action = "RejectVerification",
                    EntityType = "IdentityVerification",
                    EntityId = rejected.Id.ToString(),
                    Details = "Gender mismatch",
                    At = rejected.ReviewedAt!.Value
                },
                new AuditLog
                {
                    ActorId = admin.Id,
                    Action = "DeactivateUser",
                    EntityType = "ApplicationUser",
                    EntityId = inactive.Id,
                    Details = inactive.Email,
                    At = DateTime.UtcNow.AddDays(-1)
                });
            db.SaveChanges();
        }

        private static void SeedPaymentMethods(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
        {
            if (db.PaymentMethods.Any())
                return;

            foreach (var email in new[] { "guest1@sakan.local", "guest2@sakan.local", "guest3@sakan.local" })
            {
                var user = userManager.FindByEmailAsync(email).GetAwaiter().GetResult();
                if (user == null)
                    continue;

                var isGuest1 = email == "guest1@sakan.local";
                db.PaymentMethods.Add(new PaymentMethod
                {
                    UserId = user.Id,
                    MethodType = MethodType.Card,
                    ExpiryMonth = 12,
                    ExpiryYear = DateTime.UtcNow.Year + 3,
                    IsDefault = true,
                    IsActive = true,
                    Balance = isGuest1 ? 100m : 50000m,
                    Last4 = isGuest1 ? "1111" : email == "guest2@sakan.local" ? "2222" : "3333",
                    Brand = isGuest1 ? "Visa" : email == "guest2@sakan.local" ? "Mastercard" : "Meeza"
                });

                if (email == "guest1@sakan.local")
                {
                    db.PaymentMethods.Add(new PaymentMethod
                    {
                        UserId = user.Id,
                        MethodType = MethodType.Wallet,
                        IsDefault = false,
                        IsActive = true,
                        Balance = 5000m,
                        Last4 = "0000",
                        Brand = "Wallet"
                    });
                }
            }

            db.SaveChanges();
        }
    }
}
