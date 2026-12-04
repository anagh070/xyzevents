# Event Management System

Full-stack event registration and capacity management platform built with **ASP.NET Core Web API (.NET 11)**, **Entity Framework Core (SQLite)**, and **React (Vite)**.

---

## Features

- **Authentication & RBAC:** JWT Bearer authentication with `SuperAdmin`, `Organiser`, and `Participant` roles.
- **Event Lifecycle:** Create, edit, publish, cancel, and delete events (`Draft` -> `Published` -> `Cancelled`).
- **Booking & Capacity Control:** Transactional seat allocation (`SeatsBooked <= Capacity`), duplicate-booking prevention, instant cancellation seat release, and booking history.
- **Reporting:** Summary metrics and per-event capacity breakdown.

---

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) and `npm`
- [Git](https://git-scm.com/)

---

## Commands

### Backend (`api/`)

```powershell
# Restore & build
cd api
dotnet restore EventManagement.sln
dotnet build EventManagement.sln -c Release

# Run unit tests
dotnet test EventManagement.sln -c Release

# Run API locally (http://localhost:5110)
dotnet run --project src/EventManagement.Api/EventManagement.Api.csproj
```

### Frontend (`web/`)

```powershell
# Install dependencies
cd web
npm install

# Run dev server (http://localhost:5173)
npm run dev

# Production build (outputs to web/dist)
npm run build
```

### Health Check

```powershell
curl http://localhost:5110/health
```

### Git Workflow

```powershell
# Create feature branch from develop
git checkout develop
git pull origin develop
git checkout -b feature/<name>

# Commit & push
git add .
git commit -m "<type>: <summary>"
git push -u origin feature/<name>
```

---

## Default Development Credentials

Seeded automatically on first startup (`appsettings.Development.json`):

- **Email:** `admin@xyzevents.com`
- **Password:** `Admin@123!`

---

## Project Structure

```text
.
├── .github/workflows/   # CI (ci.yml) & Azure CD (deploy-azure.yml)
├── api/                 # ASP.NET Core solution (Domain, Application, Infrastructure, Api, UnitTests)
├── web/                 # React + Vite frontend
├── docs/                # Architecture documentation
└── README.md
```
