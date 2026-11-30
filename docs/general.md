# CARBON-KICKERS — AI Agent Context & Project Guide

## 1. Project Overview
**CARBON-KICKERS** is a gamified native Windows desktop application that transforms personal carbon footprint reduction into a competitive experience ("sustainability as a sport"). Users log daily activities—primarily transportation and destination choices—to calculate real-time carbon emissions, track CO2 savings, and compete against others.

- **Repository:** `Group-4-Junior-Project-IUP-2024`
- **Academic Context:** Computer Science Laboratory — Junior Project (Databases & Object-Based Programming)

---

## 2. Core Features & Domain Scope
When generating code, database schemas, API endpoints, or UI views, align with these six core modules:

1. **The Arena (PvP Battles):** Head-to-head friend challenges (starting on acceptance and scored by Green XP) and automated weekly community leagues with bottom-2 relegation.
2. **Smart Logging:** External API integrations (Google Places Autocomplete and Google Routes API for single-call distance measurement) combined with database-driven `TransportMode` emission factors (`ClimatiqEmissionService`) for personal CO₂ savings and standardized Green XP.
3. **Progression System:** Gamification layer featuring standardized "Green XP," unlockable badges, league tiers (Bronze to Diamond), and weekly leaderboards.
4. **Trip Tracking:** Start/end trip recording paired with route distance calculation.
5. **Carbon Emission Calculation:** Hybrid engine calculating personal CO₂ kicked against the user's profile baseline and standardized Green XP against the active `Car` reference mode.
6. **Impact Dashboard:** Historical data visualization showing cumulative CO₂ "kicked" out of the atmosphere and a 7-day daily chart.

---

## 3. Tech Stack & 3-Tier Architecture
This project uses a strict **3-Tier Architecture** (Presentation → Application/API → Data):

1. **Presentation Tier (Desktop Client):**
   - **Framework:** WPF (Windows Presentation Foundation) on .NET 10 / C#.
   - **Pattern:** Event-driven WPF views (`Views/`) communicating through a centralized `ApiClient` service.
   - **Communication:** Communicates exclusively with the Backend Web API via `HttpClient` (JSON over HTTPS).
2. **Application Tier (Backend API):**
   - **Framework:** ASP.NET Core Web API (C# / .NET 10).
   - **Responsibilities:** JWT authentication, business logic, PvP/league rules, automated weekly league provisioning (`WeeklyLeagueBackgroundService`), CO₂/XP calculations, and proxying calls to external APIs (**Google Places & Google Routes APIs**).
3. **Data Tier (Database):**
   - **Database:** PostgreSQL (Neon in production; administered locally via pgAdmin 4).
   - **ORM / Data Access:** Entity Framework Core with `Npgsql.EntityFrameworkCore.PostgreSQL` (Code-First migrations).
4. **Infrastructure & Tooling:**
   - **Cloud & Hosting:** Docker container deployed on Vercel (`Dockerfile.vercel`, `vercel.json`) + Neon PostgreSQL.
   - **Version Control:** Git & GitHub.
   - **Documentation:** See [docs/use-case-and-erd.md](use-case-and-erd.md) for current Use Case diagrams and ERD.

---

## 4. Recommended Solution Structure
Keep concerns cleanly separated across projects in a single `.NET` solution:

```text
CarbonKickers.slnx
├── CarbonKickers.Client/        # WPF Desktop App (Views, ViewModels, Services/ApiClients)
├── CarbonKickers.Api/           # ASP.NET Core Web API (Controllers)
├── CarbonKickers.Application/   # Application use cases and interfaces
├── CarbonKickers.Domain/        # Entities, enums, and domain interfaces
├── CarbonKickers.Infrastructure/# EF Core, PostgreSQL, and external API clients
├── CarbonKickers.Shared/        # Shared DTOs and request/response contracts
└── tests/
    └── CarbonKickers.Tests/    # Unit & Integration Tests
```


---

## 5. Team & Domain Ownership
- **Josh Jovancio** (`24/536680/TK/59554`) — Back-End (`CarbonKickers.Api`, PostgreSQL, External APIs)
- **Aurellia Safa Madrim** (`24/546878/TK/60781`) — Front-End (`CarbonKickers.Client`, WPF / MVVM)
- **Musa Hanif Moeljawan** (`24/533080/TK/59061`) — UI/UX (Design system, layouts, user flows)

---

## 6. Build, Run & Database Commands
Run commands from the repository root:

- **Build entire solution:** `dotnet build`
- **Run Backend API:** `dotnet run --project CarbonKickers.Api`
- **Run WPF Desktop Client:** `dotnet run --project CarbonKickers.Client`
- **Run Tests:** `dotnet test`
- **Add EF Core Migration:** `dotnet ef migrations add <MigrationName> --project CarbonKickers.Infrastructure --startup-project CarbonKickers.Api`
- **Apply Database Migrations:** `dotnet ef database update --project CarbonKickers.Infrastructure --startup-project CarbonKickers.Api`
