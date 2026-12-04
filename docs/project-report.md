# Project Report — Prasangh Events (Event Management System)

**Author:** Anagh  
**Repository:** https://github.com/anagh070/xyzevents  
**Live Deployment:** https://xyz-events-anagh-fqdkaxgbg7c2e6ft.westus3-01.azurewebsites.net  
**Health Endpoint:** https://xyz-events-anagh-fqdkaxgbg7c2e6ft.westus3-01.azurewebsites.net/health  

---

## 1. Executive Summary & Problem Statement

Organizations managing conferences, workshops, webinars, and hackathons manually through Excel sheets, emails, and Microsoft Teams face recurring operational failures:

- **Duplicate registrations** for the same event
- **No seat/capacity enforcement**, leading to overbooking
- **No authentication or role-based access control**, exposing event data
- **No centralized participant tracking or reporting**

**Prasangh Events** (built for the *XYZ Events Pvt Ltd* capstone case study) is a full-stack web application that replaces these manual workflows with a secure, role-based, seat-capped Event Management System deployed on Azure App Service.

---

## 2. Technology Stack

| Layer | Technology |
| --- | --- |
| **Backend** | ASP.NET Core Web API (.NET 11, C#) |
| **Architecture** | Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) |
| **Database** | SQLite via Entity Framework Core |
| **Authentication** | JWT Bearer Tokens + ASP.NET Identity `PasswordHasher<User>` |
| **Frontend** | React + Vite + React Router (plain CSS, no UI/chart libraries) |
| **Testing** | xUnit (`EventManagement.UnitTests`) against real in-memory SQLite |
| **CI/CD** | GitHub Actions (`ci.yml` + `deploy-azure.yml`) |
| **Cloud Hosting** | Azure App Service (Linux, Free F1 tier) |

---

## 3. System Architecture

The backend is organized into four decoupled projects under `api/src/`:

1. **`EventManagement.Domain`** — Core entities (`User`, `Event`, `Booking`) and enums (`UserRole`, `EventStatus`, `BookingStatus`). Zero external dependencies.
2. **`EventManagement.Application`** — Request/response DTOs, service interfaces (`IAuthService`, `IEventService`, `IBookingService`, `IUserService`, `IReportService`), and `ServiceResult<T>`.
3. **`EventManagement.Infrastructure`** — `AppDbContext` (EF Core + SQLite), `DbSeeder` (startup `SuperAdmin` bootstrap), `JwtTokenGenerator`, and service implementations.
4. **`EventManagement.Api`** — REST controllers, JWT/CORS/OpenAPI configuration, `/health` endpoint, and static file hosting (`wwwroot`) for the compiled React SPA.

---

## 4. Database Schema & Integrity Constraints

- **`Users`:** `Id` (Guid PK), `Name`, `Email` (unique index), `PasswordHash` (never returned by API), `Role` (`SuperAdmin`, `Organiser`, `Participant`).
- **`Events`:** `Id` (Guid PK), `Title` (max 150 chars), `Description`, `Category`, `Date`, `Venue`, `Capacity` (>= 1), `SeatsBooked`, `Status` (`Draft`, `Published`, `Cancelled`), `OrganiserId` (FK to `Users`).
- **`Bookings`:** `Id` (Guid PK), `EventId` (FK to `Events`), `UserId` (FK to `Users`), `Status` (`Active`, `Cancelled`), `CreatedAt`, `CancelledAt`.

**Database-level duplicate prevention:** A filtered unique index on `(EventId, UserId)` where `Status = 'Active'` guarantees a participant cannot hold two active bookings for the same event, while preserving historical `Cancelled` rows and allowing re-booking after cancellation.

---

## 5. Role-Based Access Control (RBAC)

| Action | SuperAdmin | Organiser | Participant |
| --- | --- | --- | --- |
| Register / Login | Yes | Yes | Yes |
| Manage User Roles | Yes | No | No |
| Create Event (Draft) | Yes | Yes | No |
| Edit / Publish / Cancel / Delete Event | Any Event | Own Events | No |
| Browse Published & Cancelled Events | Yes | Yes | Yes |
| Book Seat / Cancel Own Booking / History | No (Admin/Org) | No (Admin/Org) | Yes |
| View Event Participants & Cancel Booking | Any Event | Own Events | No |
| View Dashboard & Capacity Reports | All Events | Own Events | No |

---

## 6. Capacity & Concurrency Control

Seat allocation and cancellation run inside explicit `Serializable` database transactions:

1. **Booking (`POST /api/events/{id}/bookings`):**
   - Verifies caller has `Participant` role and event is `Published`.
   - Checks no `Active` booking exists for `(EventId, UserId)`.
   - Inside a `Serializable` transaction, re-reads the event row, verifies `SeatsBooked < Capacity`, inserts the `Active` booking, and increments `SeatsBooked`.
   - Returns `409 Conflict` (`"event full"` or `"already booked"`) on violation.

2. **Cancellation (`DELETE /api/bookings/{id}`):**
   - Verifies caller is the booking owner, event organiser, or `SuperAdmin`.
   - Inside a transaction, marks `Status = Cancelled`, sets `CancelledAt`, and decrements `SeatsBooked` (clamped at `>= 0`).

---

## 7. API Endpoints

| Method | Route | Role | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Public | Register Participant |
| `POST` | `/api/auth/login` | Public | Authenticate & issue JWT |
| `GET` | `/api/events` | Public | List Published & Cancelled events |
| `GET` | `/api/events/manage` | `Organiser`, `SuperAdmin` | List managed events |
| `GET` | `/api/events/{id}` | Public (Owner/Admin for Draft) | Get event details |
| `POST` | `/api/events` | `Organiser`, `SuperAdmin` | Create Draft event |
| `PUT` | `/api/events/{id}` | Owner, `SuperAdmin` | Update event |
| `POST` | `/api/events/{id}/publish` | Owner, `SuperAdmin` | Publish event |
| `POST` | `/api/events/{id}/cancel` | Owner, `SuperAdmin` | Cancel event |
| `DELETE` | `/api/events/{id}` | Owner, `SuperAdmin` | Delete event (0 active bookings) |
| `POST` | `/api/events/{id}/bookings` | `Participant` | Book 1 seat |
| `DELETE` | `/api/bookings/{id}` | Owner, Event Owner, `SuperAdmin` | Cancel booking |
| `GET` | `/api/me/bookings` | `Participant` | Own booking history |
| `GET` | `/api/events/{id}/bookings` | Owner, `SuperAdmin` | Event participants |
| `GET` | `/api/users` | `SuperAdmin` | List users |
| `PUT` | `/api/users/{id}/role` | `SuperAdmin` | Update user role |
| `GET` | `/api/reports/summary` | `Organiser`, `SuperAdmin` | Dashboard summary & table |
| `GET` | `/health` | Public | Service health check |

---

## 8. Testing & Verification

- **Unit Tests (`api/tests/EventManagement.UnitTests`):** 15 xUnit tests running against real in-memory SQLite databases (`Data Source=:memory:`), verifying:
  - Capacity enforcement (`SeatsBooked == Capacity` blocks next booking with `409`)
  - Duplicate booking prevention (`409 "already booked"`)
  - Cancellation seat release, history preservation, and re-booking
  - Draft/Cancelled event booking rejection
  - Role & ownership authorization
  - Password hashing and JWT issuance
- **Frontend Build:** Verified with `npm run build` (Vite production bundle).

---

## 9. CI/CD & Azure Deployment

- **CI (`.github/workflows/ci.yml`):** Runs on every push and PR to `develop` and `main` — restores NuGet packages, builds in `Release`, runs all xUnit tests, and builds the React frontend.
- **CD (`.github/workflows/deploy-azure.yml`):** Runs on push to `main` — tests the API, builds the React SPA into `api/src/EventManagement.Api/wwwroot`, publishes the .NET Web API, and deploys to Azure App Service (`xyz-events-anagh`) using `AZURE_WEBAPP_PUBLISH_PROFILE` and `AZURE_WEBAPP_NAME` secrets.
- **Configuration & Persistence:** Secrets (`Jwt__Key`, `SeedAdmin__Password`) and SQLite storage (`ConnectionStrings__DefaultConnection = Data Source=/home/data/eventmanagement.db`) are configured via Azure App Settings outside source control.
