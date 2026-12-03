# Architecture Notes — Prasangh Events Management System

## 1. Overview

The Event Management System replaces manual Excel sheets, emails, and Teams registrations for **Prasangh Events** (capstone case study: XYZ Events Pvt Ltd) with a role-based full-stack web application.

- **Backend (`api/`):** ASP.NET Core Web API (.NET 11) structured in Clean Architecture layers (`Domain`, `Application`, `Infrastructure`, `Api`) plus xUnit tests (`UnitTests`).
- **Database:** SQLite via Entity Framework Core (zero local database server setup; easy persistence on Azure App Service).
- **Authentication & Authorization:** ASP.NET Identity `PasswordHasher<User>` for PBKDF2 password hashing + stateless JWT Bearer tokens carrying `NameIdentifier`, `Email`, `Name`, and `Role` claims.
- **Frontend (`web/`):** React + Vite single-page application styled with plain CSS (no UI or chart libraries).

## 2. Solution Layers (`api/`)

| Project | Responsibility |
| --- | --- |
| `EventManagement.Domain` | Core entities (`User`, `Event`, `Booking`) and enums (`UserRole`, `EventStatus`, `BookingStatus`). No external dependencies. |
| `EventManagement.Application` | Request/response DTOs, service interfaces, `IAppDbContext`, and `ServiceResult<T>` contract. |
| `EventManagement.Infrastructure` | `AppDbContext` (EF Core + SQLite mappings & constraints), `DbSeeder` (SuperAdmin bootstrap), `JwtTokenGenerator`, and service implementations. |
| `EventManagement.Api` | HTTP controllers, JWT/CORS/OpenAPI configuration, `/health` endpoint, static file hosting for production SPA builds. |
| `EventManagement.UnitTests` | xUnit tests running against real SQLite in-memory connections to verify transactions, unique constraints, capacity enforcement, and role rules. |

## 3. Data Model & Constraints

- **Users (`Users` table):** `Id` (Guid PK), `Name`, `Email` (unique index), `PasswordHash` (never serialized in API responses), `Role` (`SuperAdmin`, `Organiser`, `Participant`).
- **Events (`Events` table):** `Id` (Guid PK), `Title` (max 150 chars), `Description`, `Category`, `Date`, `Venue`, `Capacity` (>= 1), `SeatsBooked` (kept in sync with active bookings), `Status` (`Draft`, `Published`, `Cancelled`), `OrganiserId` (FK to `Users`).
- **Bookings (`Bookings` table):** `Id` (Guid PK), `EventId` (FK to `Events`), `UserId` (FK to `Users`), `Status` (`Active`, `Cancelled`), `CreatedAt`, `CancelledAt`.
- **Database-level duplicate prevention:** A filtered unique index on `(EventId, UserId)` where `Status = 'Active'` ensures a participant cannot hold two active bookings for the same event even under concurrent requests, while preserving historical `Cancelled` rows for booking history and allowing re-booking after cancellation.

## 4. Capacity & Concurrency Control

Booking and cancellation operations run inside explicit database transactions:

1. **Booking (`POST /api/events/{id}/bookings`):**
   - Verifies caller has the `Participant` role.
   - Verifies event exists and `Status == Published`.
   - Checks no `Active` booking exists for `(EventId, UserId)`.
   - Opens a `Serializable` database transaction, re-reads the event row, checks `SeatsBooked < Capacity`, inserts the `Active` booking, and increments `SeatsBooked` in the same transaction.
   - Returns `409 Conflict` on `"event full"` or `"already booked"`.

2. **Cancellation (`DELETE /api/bookings/{id}`):**
   - Verifies caller is the booking owner, the event's organiser, or `SuperAdmin`.
   - Inside a transaction, checks booking is `Active`, sets `Status = Cancelled` and `CancelledAt = UtcNow`, and decrements `SeatsBooked` (clamped at `>= 0`).

## 5. Roles & Access Matrix

| Role | Capabilities |
| --- | --- |
| `SuperAdmin` | Seeded on startup. Manage user roles, view/edit/publish/cancel/delete any event, view all event bookings, cancel any booking, view global dashboard reports. |
| `Organiser` | Create/edit/publish/cancel/delete own events, view participants for own events, cancel bookings on own events, view dashboard reports for own events. |
| `Participant` | Self-register, browse published/cancelled events, book one seat per published event, cancel own active bookings, view full booking history. |

## 6. CI/CD & Hosting

- **CI (`.github/workflows/ci.yml`):** Triggers on pushes and PRs to `develop` and `main`. Restores NuGet packages, builds in `Release`, runs xUnit tests (failing the workflow on any test failure), and builds the Vite React app.
- **Deploy (`.github/workflows/deploy-azure.yml`):** Triggers on push to `main`. Runs tests, builds the React bundle into `api/src/EventManagement.Api/wwwroot`, publishes the .NET Web API, and deploys the unified full-stack app to Azure App Service (Free F1 tier) using `AZURE_WEBAPP_PUBLISH_PROFILE`.
