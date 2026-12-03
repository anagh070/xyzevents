# Prasangh Events — Event Management System

A full-stack Event Management System built for **Prasangh Events** (capstone case study: XYZ Events Pvt Ltd) to replace manual Excel sheets, emails, and Teams registrations with role-based access control, JWT authentication, event lifecycle management, seat-capped bookings, and dashboard reporting.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| **Backend** | ASP.NET Core Web API (.NET 11, C#) — Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) |
| **Database** | SQLite via Entity Framework Core (zero local DB server setup) |
| **Authentication** | JWT Bearer Tokens + ASP.NET Identity `PasswordHasher<User>` |
| **Frontend** | React + Vite + React Router, plain CSS (no UI or chart libraries) |
| **Tests** | xUnit (`EventManagement.UnitTests`) using real SQLite in-memory databases |
| **CI/CD** | GitHub Actions (`ci.yml` + `deploy-azure.yml`) |
| **Hosting** | Azure App Service (Free F1 tier) serving both the API and built React SPA |

---

## Repository Structure

```text
.
├── .github/workflows/
│   ├── ci.yml                  # Runs on push/PR to develop & main: restore, build, test, build web
│   └── deploy-azure.yml        # Runs on push to main: test, build SPA into wwwroot, publish & deploy
├── api/
│   ├── EventManagement.sln
│   ├── src/
│   │   ├── EventManagement.Domain/          # User, Event, Booking entities & enums
│   │   ├── EventManagement.Application/     # DTOs, interfaces, ServiceResult<T>
│   │   ├── EventManagement.Infrastructure/  # AppDbContext, DbSeeder, JWT, services
│   │   └── EventManagement.Api/             # Controllers, Program.cs, /health, config
│   └── tests/
│       └── EventManagement.UnitTests/       # Capacity, duplicate booking, auth, & event tests
├── web/                        # React + Vite frontend
├── docs/
│   └── architecture.md         # Architecture, schema, concurrency, and security notes
├── .gitignore
└── README.md
```

---

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (`11.0.x`)
- [Node.js](https://nodejs.org/) (`20+` / `22 LTS`) and `npm`
- [Git](https://git-scm.com/)
- GitHub account (for repository and GitHub Actions)
- Azure account (Free tier is sufficient for App Service F1)

---

## Local Setup & Run

### 1. Run the ASP.NET Core Backend

```bash
cd api
dotnet restore EventManagement.sln
dotnet run --project src/EventManagement.Api/EventManagement.Api.csproj
```

By default (in `Development`), the API listens on:
- **HTTP:** `http://localhost:5110`
- **HTTPS:** `https://localhost:7063`
- **Health Check:** `GET http://localhost:5110/health`
- **OpenAPI Spec (Dev):** `http://localhost:5110/openapi/v1.json`

On first start, the database (`eventmanagement.db`) is created automatically and a **Super Admin** account is seeded using `appsettings.Development.json`:
- **Email:** `admin@xyzevents.com`
- **Password:** `Admin@123!`

> **Security note:** The key in `appsettings.Development.json` is for local development only. In production, `Jwt:Key` in `appsettings.json` is empty and must be supplied via environment variables (`Jwt__Key`) or Azure App Settings (minimum 32 characters).

### 2. Run the React Frontend

Open a second terminal:

```bash
cd web
npm install
npm run dev
```

Open `http://localhost:5173` in your browser. Vite automatically proxies `/api/*` and `/health` requests to `http://localhost:5110`.

### 3. Run Unit Tests

```bash
cd api
dotnet test EventManagement.sln -c Release
```

The test suite verifies:
- Seat capacity enforcement (last seat succeeds, next returns `409 Conflict` `"event full"`, `SeatsBooked` never exceeds `Capacity`)
- Duplicate booking block (same participant cannot hold two active bookings for the same event)
- Cancellation frees a seat immediately, preserves booking history, and allows re-booking
- Draft/Cancelled events cannot be booked
- Event ownership and role-based permissions (`SuperAdmin`, `Organiser`, `Participant`)
- Password hashing, duplicate email checks, and JWT login

---

## How to Operate the Application (Role Walkthrough)

### Roles Overview

| Role | What they can do |
| --- | --- |
| **SuperAdmin** | Manage user roles, create/edit/publish/cancel/delete any event, view participants & cancel any booking, view global reports dashboard. |
| **Organiser** | Create/edit/publish/cancel/delete own events, view participants & cancel bookings on own events, view dashboard for own events. |
| **Participant** | Self-register, browse published/cancelled events, book 1 seat per published event, cancel own active bookings, view full booking history. |

### Step-by-Step Operation

1. **Bootstrap Users (SuperAdmin + Organiser + Participants)**
   - Click **Register** in the top navigation bar to create Participant accounts (e.g., an Organiser candidate and two Participants).
   - Log out and **Login** as the seeded Super Admin (`admin@xyzevents.com` / `Admin@123!`).
   - Go to **Users** (`/admin/users`) and change the Organiser candidate's role dropdown from `Participant` to `Organiser`.

2. **Create & Publish Events (Organiser or SuperAdmin)**
   - Log in as the **Organiser**.
   - Open **Manage Events** (`/organiser`).
   - Fill out Title, Category, Future Date & Time, Venue, and Capacity (e.g., `2` to easily test capacity control), then click **Create Draft**.
   - Click **Publish** on the event row so it becomes visible on **Browse Events**.

3. **Book & Cancel Seats (Participant)**
   - Log in as **Participant 1**, open **Browse Events** (`/events`), and click **Book Seat**.
   - Seats booked updates immediately; trying to book the same event again shows **Already Booked**.
   - Log in as **Participant 2** and book the remaining seat. Once `Seats Left` reaches `0`, additional participants see **Event Full** (and the API enforces this inside a serializable transaction).
   - Open **My Bookings** (`/my-bookings`) and click **Cancel** on an active booking. The booking stays visible in history as `Cancelled` with a timestamp, and the freed seat immediately becomes available again.

4. **Participants & Dashboard Reports (Organiser / SuperAdmin)**
   - On **Manage Events**, click **Participants** on any event to see all registered participants and their booking status.
   - Open **Dashboard** (`/dashboard`) to view totals (`Total Users` / `Unique Participants`, `Total Events`, `Published Events`, `Total Active Bookings`) and the per-event capacity table.

---

## API Endpoints Summary

| Method | Route | Role | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Public | Register a `Participant` account |
| `POST` | `/api/auth/login` | Public | Authenticate and receive JWT |
| `GET` | `/api/events` | Public | List `Published` and `Cancelled` events |
| `GET` | `/api/events/manage` | `Organiser`, `SuperAdmin` | List own events (Organiser) or all events (SuperAdmin) |
| `GET` | `/api/events/{id}` | Public (Owner/Admin for Draft) | Get single event details |
| `POST` | `/api/events` | `Organiser`, `SuperAdmin` | Create a `Draft` event |
| `PUT` | `/api/events/{id}` | Owner, `SuperAdmin` | Edit event details |
| `POST` | `/api/events/{id}/publish` | Owner, `SuperAdmin` | Publish a draft event |
| `POST` | `/api/events/{id}/cancel` | Owner, `SuperAdmin` | Cancel an event (remains visible as `Cancelled`) |
| `DELETE` | `/api/events/{id}` | Owner, `SuperAdmin` | Delete an event with 0 active bookings |
| `POST` | `/api/events/{id}/bookings` | `Participant` | Book one seat (transactional capacity check) |
| `DELETE` | `/api/bookings/{id}` | Booking Owner, Event Owner, `SuperAdmin` | Cancel booking and free seat |
| `GET` | `/api/me/bookings` | `Participant` | View own booking history |
| `GET` | `/api/events/{id}/bookings` | Owner, `SuperAdmin` | View participants for an event |
| `GET` | `/api/users` | `SuperAdmin` | List all users |
| `PUT` | `/api/users/{id}/role` | `SuperAdmin` | Update a user's role |
| `GET` | `/api/reports/summary` | `Organiser`, `SuperAdmin` | Dashboard summary & per-event capacity table |
| `GET` | `/health` | Public | Health check (`200 OK`) |

---

## GitHub Setup & Branching Workflow

1. Create a new repository on your personal GitHub account (e.g., `xyz-events-management`).
2. Initialize Git locally and set up `main` and `develop` branches:
   ```bash
   git init
   git add .
   git commit -m "chore: initial full-stack event management capstone"
   git branch -M main
   git remote add origin https://github.com/<your-username>/<your-repo>.git
   git push -u origin main

   git checkout -b develop
   git push -u origin develop
   ```
3. Do daily work on feature branches off `develop` (e.g., `git checkout -b feature/booking-validation`), open Pull Requests into `develop` (CI runs automatically via `.github/workflows/ci.yml`), and merge `develop` into `main` via PR to trigger Azure deployment.

---

## Azure App Service (Free F1) Deployment Guide

The `deploy-azure.yml` workflow builds the React SPA into `api/src/EventManagement.Api/wwwroot`, runs all unit tests, publishes the .NET Web API, and deploys the single combined app to Azure App Service.

### Step 1: Create the Azure Web App
1. Sign in to the [Azure Portal](https://portal.azure.com).
2. Click **Create a resource** -> **Web App**.
3. Configure:
   - **Name:** globally unique name (e.g., `xyz-events-anagh`)
   - **Publish:** `Code`
   - **Runtime stack:** `.NET 11` (Linux or Windows; Linux recommended)
   - **Pricing plan:** **Free F1**
4. Click **Review + create** -> **Create**.

### Step 2: Configure App Settings (Environment Variables)
In your Web App -> **Settings** -> **Environment variables** -> **App settings**, add:

| Name | Value |
| --- | --- |
| `Jwt__Key` | A strong random secret (at least 32 characters) |
| `Jwt__Issuer` | `EventManagement.Api` |
| `Jwt__Audience` | `EventManagement.Web` |
| `ConnectionStrings__DefaultConnection` | `Data Source=/home/data/eventmanagement.db` (Linux) or `Data Source=D:\home\data\eventmanagement.db` (Windows) |
| `SeedAdmin__Email` | `admin@xyzevents.com` |
| `SeedAdmin__Password` | A strong admin password for your live demo |

Click **Apply** / **Save**. (Using `/home/data/` keeps the SQLite database outside `wwwroot` so redeployments do not wipe your data.)

### Step 3: Connect GitHub Actions Secrets
1. In Azure Portal -> your Web App -> **Overview** -> click **Download publish profile** (enable Basic Auth publishing credentials under **Configuration** if disabled).
2. In your GitHub repo -> **Settings** -> **Secrets and variables** -> **Actions** -> **New repository secret**, add:
   - `AZURE_WEBAPP_NAME`: exact name of your Azure Web App (e.g., `xyz-events-anagh`)
   - `AZURE_WEBAPP_PUBLISH_PROFILE`: paste the entire XML content of the downloaded `.PublishSettings` file.

### Step 4: Trigger Deployment
Merge `develop` into `main` (or push to `main`). Check the **Actions** tab in GitHub, wait for **CD - Deploy to Azure App Service** to turn green, and verify:
- `https://xyz-events-anagh-fqdkaxgbg7c2e6ft.westus3-01.azurewebsites.net/health` returns `{"status":"healthy",...}`
- `https://xyz-events-anagh-fqdkaxgbg7c2e6ft.westus3-01.azurewebsites.net/` loads the React UI.

---

## 5–10 Minute Assessment Demo Checklist

- [ ] Show GitHub repository (`main` + `develop` branches, clean commits, PRs, README)
- [ ] Show green GitHub Actions CI/CD runs
- [ ] Open live Azure URL and `/health` endpoint
- [ ] Register a new Participant account and browse published events
- [ ] Log in as Super Admin, promote an account to Organiser
- [ ] Log in as Organiser, create a Draft event (e.g., capacity = 1 or 2), publish it
- [ ] Book seats as Participants until full; demonstrate `"already booked"` and `"event full"` enforcement
- [ ] Cancel a booking and show the freed seat + preserved booking history
- [ ] Show Dashboard totals and per-event capacity report
