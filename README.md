# Group-4-Junior-Project-IUP-2024

## Team Member

1. Musa Hanif Moeljawan | 24/533080/TK/59061
2. Aurellia Safa Madrim | 24/546878/TK/60781
3. Josh Jovancio | 24/536680/TK/59554

## Project Description

**CARBON-KICKERS** is a gamified native Windows (WPF) desktop application backed by an ASP.NET Core Web API and PostgreSQL that turns sustainable daily commuting into a sport. Users log trips between real locations, see personal CO₂ emissions saved against their usual commute mode, and earn standardized **Green XP** to unlock badges, climb weekly leagues, rank on the leaderboard, and challenge friends in 1v1 Arena battles.

## Core Features

1. **Smart Trip Logging & Hybrid Scoring:**
   - Place autocomplete via **Google Places API** and single-call route distance measurement via **Google Routes API**.
   - **Personal CO₂ Kicked:** Measured against the user's saved profile baseline ("Your usual ride") for honest personal impact on the Dashboard and Trip History.
   - **Standardized Green XP:** Measured against the active `Car` reference mode in PostgreSQL using mode-greenness weighting and diminishing distance returns beyond 10 km, ensuring fair competition regardless of personal baseline or long transit commutes.
2. **Impact Dashboard & Trip History:** Visualizes cumulative CO₂ kicked, last 7 days of personal impact, total trips, Green XP, and detailed trip history.
3. **Progression & Badges:** Automatically unlocks achievement badges when a player's `GreenXp` reaches badge thresholds.
4. **Weekly Leaderboard:** Ranks players each Monday–Sunday by standardized weekly Green XP, displaying the active `Car` standard baseline at the top.
5. **Automated Weekly Leagues:** Automatically provisions Monday–Sunday leagues (`Bronze`, `Silver`, `Gold`, `Diamond`) from active tier rules via both a background worker and on-demand provisioning, including bottom-2 relegation for leagues with 4+ players.
6. **The Arena (1v1 PvP Battles):** Challenge other users to 3-, 7-, or 14-day XP battles that start at the moment of acceptance.
7. **Admin Panel:** Role-gated management for weekly league verification, badges, transport modes, and next-week league tier rules.

---

## Product Demo & Access Information

* **Hosted Backend API:** `https://jun-pro.vercel.app/` (containerized ASP.NET Core Web API connected to Neon PostgreSQL; Swagger UI is available at `/swagger` when running locally in `Development`).
* **Desktop Client (`CarbonKickers.Client`):** Native Windows WPF app pre-configured in [ApiClient.cs](CarbonKickers.Client/Services/ApiClient.cs) to connect to the hosted API.
  * **Quick Demo (Standalone `.exe`):** Download `CarbonKickers.Client.exe` from the repository's **Releases** page (`https://github.com/aureligius/Group-4-Junior-Project-IUP-2024/releases`) and run it on Windows 10/11 (no .NET SDK required; if Windows SmartScreen prompts for an unsigned app, click **More info** → **Run anyway**).
  * **Run from Source:** Clone the repo and run `dotnet run --project CarbonKickers.Client`.
* **Member Demo Access:**
  1. Launch the desktop client (see setup below).
  2. Click **Create an account** on the login screen.
  3. Enter a username (3–50 chars), email, password (min 8 chars), and select **Your usual ride** (defaults to `Car`).
  4. Sign in with your new account to start logging trips and competing immediately.
* **Admin Access:** Admin screens require a user whose `Role` is set to `Admin` in the `Users` table. (No admin credentials or API secrets are committed to source control.)

---

## Setup & Local Development

### Prerequisites
* **Windows 10/11** (required to build and run the WPF client `CarbonKickers.Client`)
* **.NET 10 SDK**
* **PostgreSQL** (local instance or Neon connection string) and **Google Maps API Key** (Places API New + Routes API enabled) for running `CarbonKickers.Api` locally

### Configure Secrets (Local API)
Store sensitive configuration in `CarbonKickers.Api` using .NET User Secrets or environment variables (never commit secrets to `appsettings.json`):

```powershell
dotnet user-secrets --project CarbonKickers.Api set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=carbonkickers;Username=postgres;Password=YOUR_PASSWORD"
dotnet user-secrets --project CarbonKickers.Api set "Jwt:Key" "YOUR_SIGNING_KEY_AT_LEAST_32_CHARACTERS_LONG"
dotnet user-secrets --project CarbonKickers.Api set "GoogleMaps:ApiKey" "YOUR_GOOGLE_MAPS_API_KEY"
```

### Build, Migrate, Run & Test

```powershell
# 1. Build the solution
dotnet build CarbonKickers.slnx

# 2. Apply EF Core migrations to PostgreSQL
dotnet ef database update --project CarbonKickers.Infrastructure --startup-project CarbonKickers.Api

# 3. Run the unit test suite (30 tests)
dotnet test tests/CarbonKickers.Tests/CarbonKickers.Tests.csproj

# 4. Start the local Backend API (optional if using the hosted API)
dotnet run --project CarbonKickers.Api

# 5. Start the WPF Desktop Client
dotnet run --project CarbonKickers.Client
```

---

## Brief Usage Guide

1. **Sign Up / Log In:** Register an account and choose your habitual **usual ride** (`Car`, `Motorcycle`, `Bus`, `Train`, `Bicycle`, or `Walk`).
2. **Log a Trip:** Open **Log a trip**, type at least 3 characters in **From** and **To**, pick place suggestions, choose **How you travelled**, and click **SAVE TRIP**. You can update your profile's usual ride anytime via **Change usual ride**.
3. **View Trip Complete & Dashboard:** See your **Green XP earned** (standardized), personal **kg of CO₂ kicked** (vs. your usual ride), tier progress bar, any unlocked badges, and your 7-day impact chart on the **Dashboard**.
4. **Compete:**
   * **Leaderboard:** View weekly rankings by Green XP with the active `Car` baseline displayed at the top.
   * **Weekly league:** Auto-joins the Monday–Sunday league matching your tier; finish outside the bottom 2 (in 4+ player leagues) to avoid relegation next week.
   * **Arena:** Search for a friend, pick a 3-, 7-, or 14-day battle, and send a challenge. Scoring starts when your opponent clicks **ACCEPT**.
5. **Admin Panel (Admin role only):** View platform metrics, manage transport modes/badges, configure next week's tier rules, and verify current-week leagues.

---

## Documentation & Diagrams

* **Use Cases & Current ERD:** [docs/use-case-and-erd.md](docs/use-case-and-erd.md)
* **Architecture & Developer Guide:** [docs/general.md](docs/general.md)
* **UI/UX Design System:** [DESIGN.md](DESIGN.md)
* **Product Brief:** [PRODUCT.md](PRODUCT.md)
* **Earlier Class Diagram Snapshot:** `ERD.png` *(predates profile baseline, standardized XP, and league tier rules; see [docs/use-case-and-erd.md](docs/use-case-and-erd.md) for the current schema and use cases)*

---

## Verification & Black-Box Testing Summary

Automated service and domain tests live in `tests/CarbonKickers.Tests/` (**30/30 passing** via `dotnet test`), complemented by end-to-end functional checks:

| Area | Test Scenario | Expected Outcome | Status |
|---|---|---|---|
| **Authentication** | Register with valid details + baseline mode; reject duplicate email; verify login & wrong password | Account created with hashed password & baseline; duplicate/invalid rejected | Verified (`UserAuthServiceTests`) |
| **Emission & Hybrid Trip** | Log Walk trip with `Bicycle` personal baseline vs. `Car` standard mode | Personal `Co2SavedKg = 0`, standardized `XpEarned = 9`, single Maps route call, atomic save | Verified (`TripLogTests`, `TripServiceTests`) |
| **Mode Fairness** | Compare 5 km Walk vs. 30 km Bus | 5 km Walk (`9 XP`) scores higher than 30 km Bus (`7 XP`) | Verified (`TripLogTests`) |
| **Profile Baseline** | Fetch default profile baseline (`Car` fallback) and update via `UpdateBaselineModeAsync` | Profile persists updated `DefaultBaselineTransportModeId` | Verified (`UserProfileServiceTests`) |
| **Badges** | Earn XP crossing badge thresholds repeatedly | Eligible badges awarded exactly once | Verified (`BadgeServiceTests`) |
| **Leaderboard** | Walk 5 km as `Bicycle`-baseline vs. `Car`-baseline user | Equal trips score equal `WeeklyXp` and rank fairly | Verified (`LeaderboardServiceTests`) |
| **Weekly Leagues** | Open league with active rules; simulate 4-player week ending with bottom-2 rank | Weekly leagues auto-created; rank 4 of 4 in `Silver` relegated to `Bronze` next week | Verified (`LeagueServiceTests`) |
| **Arena PvP** | Reject self/duplicate challenge; accept pending invite; compare Walk XP across baselines | Battle window starts on acceptance; pre-accept trips excluded; equal Walk trips tie on XP | Verified (`ChallengeServiceTests`) |

---

## Branch Naming

`<type>/<short_description>.<name>`

- `<type>` :
  - `feature`: adding new feature
  - `fixing`: fixing a feature

## Commit Message

`<type>[scope]: <short_summary>`

- `<type>` :
  - `feat`: adding new feature
  - `fix`: fixing a feature

## Structure

```text
CarbonKickers/
├── CarbonKickers.slnx
├── CarbonKickers.Client/          # WPF desktop client (Views, ApiClient, Themes)
├── CarbonKickers.Api/             # ASP.NET Core Web API (Controllers, BackgroundService)
├── CarbonKickers.Application/     # Service interfaces and league catalog
├── CarbonKickers.Domain/          # Entities, enums, and domain interfaces
├── CarbonKickers.Infrastructure/  # EF Core (PostgreSQL), migrations, and service implementations
├── CarbonKickers.Shared/          # Shared DTOs and request/response contracts
├── docs/                          # Use cases, ERD, architecture guide, and diagrams
└── tests/
    └── CarbonKickers.Tests/       # xUnit unit and service tests
```
