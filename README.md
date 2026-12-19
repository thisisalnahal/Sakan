# Sakan

Property Rental & Co-Living Marketplace, an ASP.NET Core MVC application built for the Digital Egypt Builders Initiative (DEBI).

Guests search for places, book them with a deposit and installments, check in and review. Hosts list properties and units, approve requests, and get paid. Admins verify identities, moderate listings, resolve disputes, and watch the money side.

---

## Tech stack

| Layer | What it uses |
| --- | --- |
| Framework | ASP.NET Core MVC on **.NET 10** (`net10.0`) |
| Data | EF Core 10 + **SQL Server**, code-first with migrations |
| Auth | ASP.NET Core Identity (roles: `Admin`, `Host`, `Guest`), cookie auth, 6-digit email OTP for verification and password reset |
| Real-time | SignalR (`/chatHub` for booking chat, `/notificationHub` for the notification bell) |
| Background work | `MaintenanceHostedService` runs scheduled domain tasks every 60s |
| Front end | Razor views, Bootstrap, hand-written CSS, vanilla JS |
| Solution | `Sakan.slnx` with three projects (`.slnx` needs .NET 10 SDK or Visual Studio 2022 17.13+) |

No external services are required to run it: no payment gateway, no maps API key, no cloud storage.

## Project layout

```
Final Project/Sakan/
├── Sakan.slnx
├── Sakan.DAL/          # data access
│   ├── Entities/       # 36 entities (Property, RentalUnit, Listing, Booking, Dispute, ...)
│   ├── Enums/          # per-aggregate status enums
│   ├── DataBase/       # ApplicationDbContext + entity configurations
│   ├── Migrations/     # 8 migrations
│   ├── Repositories/   # interfaces + implementations
│   ├── Identity/       # ApplicationUser, claims factory
│   └── Seeders/        # roles, admin, demo data
├── Sakan.BLL/          # business logic
│   ├── Service/        # 75 services (Booking, Payment, Ledger, Dispute, ...)
│   ├── ModelVM/        # view models grouped by area
│   ├── Options/        # PlatformOptions, EmailOptions
│   └── DependencyInjection.cs
└── Sakan.PL/           # presentation
    ├── Controllers/    # 37 controllers + 2 abstract bases (Guest, Host, Admin by name)
    ├── Views/          # 109 Razor views, layouts per area
    ├── Hubs/           # ChatHub, NotificationHub
    ├── Services/       # SignalR notification publisher, maintenance runner
    └── wwwroot/
```

`Mini Project/HelpDeskTicketingSystem/` is a separate console exercise from an earlier module. It is not part of the Sakan web app.

## Running it locally

### Prerequisites

- .NET 10 SDK (`dotnet --version` should print 10.x)
- SQL Server 2019+ or SQL Server LocalDB (Windows), or SQL Server in Docker (any OS)
- EF tools (restored from the repo's tool manifest)

### Steps

```bash
# 1. clone
git clone https://github.com/thisisalnahal/Sakan.git
cd "Sakan/Sakan/Final Project/Sakan"

# 2. restore the local EF tool
cd Sakan.PL && dotnet tool restore && cd ..

# 3. build
dotnet build Sakan.slnx

# 4. run (Development environment)
dotnet run --project Sakan.PL
```

On first run the app applies migrations, seeds the roles, creates the admin, and seeds demo data. Open the URL printed in the console (usually `https://localhost:7xxx`).

The Development connection string lives in `Sakan.PL/appsettings.Development.json`:

```
Server=.;Database=Sakan;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true
```

That works on Windows with the default SQL Server / LocalDB instance. If you use SQL authentication or Docker instead, replace it, for example:

```
Server=localhost,1433;Database=Sakan;User Id=sa;Password=<your password>;MultipleActiveResultSets=true;TrustServerCertificate=true
```

`appsettings.json` ships with an empty `DefaultConnection`, so the app will not start outside Development until you supply one (environment variable `ConnectionStrings__DefaultConnection` works well for that).

### Demo accounts

Seeded only in Development, all already email-verified:

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@sakan.local` | `Admin@12345` |
| Host | `host1@sakan.local`, `host2@sakan.local` | `Demo@12345` |
| Guest | `guest1@sakan.local`, `guest2@sakan.local`, `guest3@sakan.local` | `Demo@12345` |
| Deactivated guest | `inactive@sakan.local` | `Demo@12345` |

Hosts hold both the `Host` and `Guest` roles, so they can book as well as host. The admin credentials come from `Seed:AdminEmail` / `Seed:AdminPassword` in `appsettings.json`; change them before any deployment.

### Registering a new account

New sign-ups get a 6-digit code by email. Set `Email:UserName`, `Email:Password` (a Gmail app password), and `Email:FromAddress` in configuration, or the account is created but cannot be verified. For demos, use the seeded accounts above.

## What is implemented

**M1: Accounts and trust foundation**
Registration with OTP email verification, login with role routing, forgot-password with OTP, profile editing, become-a-host, identity verification submissions with admin approval/rejection, saved payment methods, audit log, admin user management (activate/deactivate, search, sort).

**M2: Properties and listings**
Properties with addresses, rental units, shared spaces, listings with prices and amenities, image uploads, cancellation policies with rule tables, explore/search with filters, listing details, favorites and wishlists.

**M3: Bookings, calendar, messaging**
Availability blocks and a per-listing booking calendar that blocks booked days, booking flow driven by an explicit state machine (`Pending → Confirmed → CheckedIn → Completed`, plus `Rejected`, `Expired`, `Cancelled`), host request inbox, guest trips, Google Maps links on listings and bookings, SignalR chat per booking, in-app notifications with a live bell.

**M4: Money**
Simulated payment lifecycle: authorization, capture of the first installment, refunds by cancellation rule, security deposits and their release, installment schedules processed in the background, host earnings, payouts, host penalties with tiered rates, a transaction ledger with idempotency keys, plus admin ledger, deposits, payouts and penalties screens. Money dates typed by admins are Cairo dates converted to UTC (`FinanceHelpers`), so reports line up with local days.

**M5: Trust**
Disputes with evidence uploads and admin resolution, listing reviews, user reviews, trust statistics, and the conversations behind booking chat.

**Background jobs** (every 60 seconds): expire pending bookings, start stays, complete stays, process installments, release deposits, release payouts.

## Configuration reference

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection |
| `Seed:AdminEmail`, `Seed:AdminPassword` | First admin account |
| `Email:Host/Port/EnableSsl/UserName/Password/FromAddress/FromName` | SMTP for OTP mail |
| `Platform:CommissionRate` | Platform cut on bookings (default 0.10) |
| `Platform:PendingApprovalHours` | How long a host has to answer a request (24) |
| `Platform:IssueWindowHours`, `DamageWindowHours` | Windows for reporting problems and damage |
| `Platform:MaintenanceIntervalSeconds` | Background job cadence (60) |
| `Platform:HostPenaltyTiers` | Penalty rate by how late the host cancels |
| `Storage:RootPath` | Upload folder, default `App_Data/uploads` (outside wwwroot) |

## Known limitations

- **Payments are simulated.** Payment methods carry a balance in the database; there is no gateway integration. Fine for the course, not for production.
- **Development is Windows-oriented.** The dev connection string assumes a local SQL Server instance.
- **No automated tests and no CI.** Everything is verified manually.
- **Secrets are committed** for the seeded admin and demo users. Rotate before any public deployment.
- **50 build warnings** remain, mostly non-nullable properties on entities and view models that EF or model binding fills; a handful are real possible-null dereferences.
- Debug logging in `Program.cs` (`SakanDiagnostics`) writes to the Desktop folder and should be removed before submission.

## Team

Contributors on the repo: `thisisalnahal`, `Ahmed_Al-Nahhal`, `SaraOsama122`, `Mostafa`, `Mostafa Omran`, `mohamedbahaaa30`, `MohanadTamerDev`, `engineermohanad`.
