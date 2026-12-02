# Event Management System - Technical Specification

Dec 2, 2026 · @Anagh

A web app that replaces Excel, email and Teams for event registration at XYZ Events Pvt Ltd. It has three roles, JWT login, event publishing, seat-capped bookings and a basic dashboard.

## 1. Scope

The system lets XYZ Events staff publish events, take registrations with a seat limit, and view simple reports. It replaces Excel, email and Teams.

- In scope: login with three roles, event create/edit/publish, booking and cancellation, capacity control, dashboard.
- Out of scope: payments, real email sending, QR check-in, mobile app.
- Course add-ons from the session deck (password reset, categories, waitlist) are optional and marked in section 4.

## 2. Tech stack

- Frontend: React (Vite), plain CSS, no UI library.
- Backend: ASP.NET Core Web API (C#). The course teaches only .NET, so this is the confirmed backend.
- Auth: JWT bearer tokens, passwords hashed with ASP.NET Identity.
- Storage: SQLite through Entity Framework Core, so no database server is needed locally.
- Source control and CI: GitHub with GitHub Actions.
- Hosting: Azure App Service (free tier).

## 3. Roles and permissions

| Action | Super Admin | Event Organiser | Participant |
| --- | --- | --- | --- |
| Log in / register | Yes | Yes | Yes |
| Create event | Yes | Yes | No |
| Edit own event | Yes | Yes | No |
| Edit any event | Yes | No | No |
| Publish / cancel event | Yes | Own events | No |
| View published events | Yes | Yes | Yes |
| Book / cancel own booking | Yes | Yes | Yes |
| See bookings for an event | Yes | Own events | No |
| View own booking history | Yes | Yes | Yes |
| Create / change user roles | Yes | No | No |
| View all reports | Yes | Own events | No |

## 4. Features

**Login and roles**

- Register (Participant only) and log in with email and password.
- Login returns a JWT. Every protected route checks the token and the role.
- Super Admin is seeded on first start.
- Password reset and profile update (optional, from course deck).

**Event management**

- Create, edit and delete an event: title, description, category, date, venue, capacity.
- New events start as Draft. Publishing makes them visible to participants.
- Cancelling an event keeps it visible with status Cancelled.
- Event list shows seats booked and seats left.

**Booking management**

- Book one seat on a published event that is not full.
- A participant cannot book the same event twice.
- Cancel own booking; the freed seat becomes available at once.
- Participant sees full booking history (active and cancelled).
- Waitlist: optional, from course deck.

**Capacity control**

- Seats are checked and counted on the server, in one step, so two bookings cannot exceed capacity. See section 7.

**Reports**

- Dashboard with totals and a per-event table of seats and participants.

## 5. Data model

| Table | Field | Type | Notes |
| --- | --- | --- | --- |
| User | Id | GUID | Primary key |
| User | Name | text | Required |
| User | Email | text | Unique, required |
| User | PasswordHash | text | Hashed, never returned by the API |
| User | Role | text | SuperAdmin, Organiser, Participant |
| Event | Id | GUID | Primary key |
| Event | Title | text | Required, max 150 characters |
| Event | Description | text | Optional |
| Event | Category | text | Optional (course add-on) |
| Event | Date | datetime | Must be in the future when created |
| Event | Venue | text | Required |
| Event | Capacity | integer | Minimum 1 |
| Event | SeatsBooked | integer | Starts at 0; kept in step with active bookings |
| Event | Status | text | Draft, Published, Cancelled |
| Event | OrganiserId | GUID | Links to User |
| Booking | Id | GUID | Primary key |
| Booking | EventId | GUID | Links to Event |
| Booking | UserId | GUID | Links to User |
| Booking | Status | text | Active or Cancelled |
| Booking | CreatedAt | datetime | Set by server |
| Booking | CancelledAt | datetime | Set when cancelled |

A unique index on (EventId, UserId) stops duplicate bookings at the database level.

## 6. API endpoints

| Method | Route | Role | Purpose |
| --- | --- | --- | --- |
| POST | /api/auth/register | Public | Create a Participant account |
| POST | /api/auth/login | Public | Return a JWT |
| GET | /api/events | Public | List published events |
| GET | /api/events/{id} | Public | One event with seats left |
| POST | /api/events | Organiser, Admin | Create a draft event |
| PUT | /api/events/{id} | Owner, Admin | Edit an event |
| POST | /api/events/{id}/publish | Owner, Admin | Set status to Published |
| POST | /api/events/{id}/cancel | Owner, Admin | Set status to Cancelled |
| DELETE | /api/events/{id} | Owner, Admin | Delete an event with no active bookings |
| POST | /api/events/{id}/bookings | Participant | Book a seat |
| DELETE | /api/bookings/{id} | Booking owner, Admin | Cancel a booking |
| GET | /api/me/bookings | Participant | Own booking history |
| GET | /api/events/{id}/bookings | Owner, Admin | Participants for one event |
| GET | /api/users | Admin | List users |
| PUT | /api/users/{id}/role | Admin | Change a user's role |
| GET | /api/reports/summary | Organiser, Admin | Totals for the dashboard |

## 7. Capacity and booking rules

The server applies these steps. The frontend only shows the result.

1. Check the user is logged in and has the Participant role.
2. Check the event Status is Published. If not, refuse.
3. Check no Active booking exists for this user and event. If one exists, refuse with "already booked".
4. Start a database transaction.
5. Re-read the event row and check SeatsBooked is less than Capacity. If not, refuse with "event full".
6. Insert the Booking with Status Active and add 1 to SeatsBooked.
7. Commit. Return the booking.

Cancelling a booking:

1. Check the user owns the booking, or is Admin or the event owner.
2. Check the booking is Active. If not, do nothing.
3. Set Status to Cancelled, set CancelledAt, and subtract 1 from SeatsBooked, in one transaction.

Rule: SeatsBooked never goes above Capacity and never goes below 0.

## 8. Pages and reports

- **Login / Register:** email and password forms. Shows an error message on failure.
- **Browse events:** list of published events with date, venue, seats left. Button to book.
- **My bookings:** Participant's active and cancelled bookings, with a cancel button on active ones.
- **Organiser:** list of own events with status, seats booked and capacity. Forms to create, edit, publish and cancel.
- **Event bookings:** table of participants for one event, with name, email and booking date.
- **Admin users:** table of users with a role dropdown.
- **Dashboard:** total users, total events, total active bookings, and a per-event table of seats booked, capacity and seats left.

All pages use plain HTML layout with simple CSS. No charts library.

## 9. Repository, CI/CD and Azure

- **Repo:** one GitHub repo under your own account. Folders: `api/` (ASP.NET Core), `web/` (React), `docs/`, `README.md`.
- **Branches:** `main` (deployed) and `develop` (daily work). Feature branches merge to `develop` by pull request.
- **GitHub Actions, on every push and pull request:** restore, build in Release mode, run unit tests. The run fails if any test fails.
- **GitHub Actions, on push to main:** build the React app, publish the API, deploy both to Azure App Service.
- **Azure:** App Service (Free F1) for the API, and a static host or the same App Service for the React build.
- **Secrets:** the JWT key and publish profile are stored as GitHub secrets and App Service settings. Nothing secret is committed.
- **Health check:** `GET /health` returns 200 for the demo and for monitoring.

## 10. Build checklist

- [ ] Repo created with `develop` and `main` branches
- [ ] Login, register and JWT working; roles enforced on every protected route
- [ ] Event create, edit, publish and cancel working
- [ ] Booking, duplicate-booking block, cancel and history working
- [ ] Capacity test: last seat booked, next booking refused
- [ ] Unit tests for capacity and duplicate rules pass
- [ ] Dashboard shows correct totals
- [ ] GitHub Actions CI green on `develop`
- [ ] Deployed to Azure; live URL works
- [ ] README covers setup, roles, and deploy steps
- [ ] Demo video, 5 to 10 minutes: register, book, cancel, roles, deploy

## Open questions

- Backend: ASP.NET Core confirmed, since the course teaches only .NET.
- Which of the course add-ons (password reset, waitlist, categories) are required?
