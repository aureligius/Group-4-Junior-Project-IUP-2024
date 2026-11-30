# Carbon Kickers — Use Case & Entity-Relationship Documentation

> **Note:** This document reflects the current codebase and PostgreSQL schema (including user profile baselines, standardized Green XP scoring, XP-based PvP challenges, and automated weekly league provisioning/relegation), superseding the earlier class diagram snapshot.

---

## 1. Use Case Diagram

![alt text](image/useCase.png)

---

## 2. Core Use Case Specifications

| ID | Use Case | Primary Actor | Precondition | Main Flow | Outcome |
|---|---|---|---|---|---|
| **UC-01** | Register & Set Usual Ride | Member | Unique username & email | User submits username, email, password (min 8 chars), and optional usual transport mode (`Car` default). API hashes password and saves `User`. | Account created with `DefaultBaselineTransportModeId`. |
| **UC-02** | Log In | Member / Admin | Registered account | User submits email & password. API verifies password hash and issues an 8-hour signed JWT token. | Client stores Bearer token and opens `MainWindow`. |
| **UC-03** | Update Personal Baseline | Member | Authenticated | User changes their usual ride from `LogTripView` (`PUT /api/users/me/baseline`). | Future trips measure personal CO₂ kicked against the new baseline without affecting competitive XP. |
| **UC-04** | Log a Trip | Member | Authenticated | User selects origin/destination from Google Places autocomplete and picks actual travel mode. API computes route distance once via Google Routes, calculates personal `Co2SavedKg` vs. user's baseline and standardized `XpEarned` vs. active `Car` mode (with mode-greenness ratio & diminishing returns beyond 10 km), awards eligible badges, joins current week's league, and saves atomically. | `TripLog` saved; `TotalCo2SavedKg` and `GreenXp` updated; payout screen displays results. |
| **UC-05** | View Dashboard & History | Member | Authenticated | Dashboard loads total XP, personal CO₂ saved, baseline mode name, 7-day daily impact chart, and compete summaries; History lists past trips. | User tracks personal impact and weekly progress. |
| **UC-07** | View Weekly Leaderboard | Member | Authenticated | API groups current Monday–Sunday `TripLogs`, displays the active `Car` standard baseline reference banner, and ranks players by weekly `XpEarned`. | User sees weekly rank, XP, and personal CO₂ kicked. |
| **UC-08 / UC-10** | Weekly League & Auto-Provisioning | Member / Scheduler | Active `LeagueTierRules` configured | Background worker (and on-demand provisioner) creates Monday–Sunday `Leagues` from active `LeagueTierRules`. When a user logs a trip or opens Weekly League, they join the tier matching `GreenXp`, or drop one tier if they finished in the bottom 2 of a 4+ player league last week. | Weekly standings ranked by weekly `XpEarned`, with relegation zone shown for 4+ player leagues. |
| **UC-09** | 1v1 Arena Challenge | Member | Authenticated; no active/pending battle with same opponent | Challenger selects opponent and duration (3, 7, or 14 days). When opponent accepts, `StartDate` resets to acceptance time (`EndDate = StartDate + duration`). Trips logged within `[StartDate, EndDate)` accumulate `XpEarned` for each player until resolved. | Winner (`ChallengerXp >= OpponentXp`) recorded on expiration. |
| **UC-11 / UC-12** | Admin Management | Admin | JWT with `Role = Admin` | Admin views system summary (`Users`, `Trips`, `Co2SavedKg`, `BadgesUnlocked`, `ActiveChallenges`, `ActiveLeagues`), creates/edits badges, transport modes, and next-week tier rules, or manually triggers weekly league verification. | Platform catalog and future tier rules updated safely without altering the current week's snapshot. |

---

## 3. Entity-Relationship Diagram (ERD)

![alt text](image/ERD.png)


---

## 4. Relational Constraints & Integrity Rules

* **Unique Constraints:**
  * `Users`: unique indexes on `Email` and `Username`.
  * `TransportModes`: unique index on `ModeName` (seeded with `Walk`, `Bicycle`, `Bus`, `Motorcycle`, `Car`, `Train`).
  * `LeagueTierRules`: unique index on `TierName` (seeded with `Bronze`, `Silver`, `Gold`, `Diamond`).
  * `UserBadges`: composite unique index on `(UserId, BadgeId)` so each badge is awarded at most once per user.
  * `LeagueParticipants`: composite unique index on `(UserId, LeagueId)` so a user cannot join the same weekly league twice.
  * `Leagues`: composite unique index on `(TierName, StartDate, EndDate)` to prevent duplicate leagues during concurrent weekly auto-provisioning.
* **Referential Integrity:**
  * `DeleteBehavior.Restrict` on `TransportModes` and `Challenges` protects historical trip logs and battle records from accidental cascade deletion.
  * `DeleteBehavior.Cascade` cleans up dependent `TripLogs`, `UserBadges`, and `LeagueParticipants` if a `User`, `Badge`, or `League` is deleted.
* **Defaults:**
  * `TransportModes.IsActive` and `LeagueTierRules.IsActive` default to `true`.
  * `User.Role` defaults to `Member` (`UserRole` stored as string).
  * `Challenge.Status` defaults to `Pending` (`ChallengeStatus` stored as string).
