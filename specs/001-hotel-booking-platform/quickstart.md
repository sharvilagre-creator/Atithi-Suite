# Quickstart Guide: Atithi Suite – Hotel Booking Platform

**Branch**: `001-hotel-booking-platform` | **Updated**: 2026-04-26

---

## Prerequisites

| Requirement | Version | Notes |
|-------------|---------|-------|
| .NET SDK | 8.0+ | `dotnet --version` to verify |
| Node.js | 20 LTS+ | `node --version` to verify |
| SQL Server | 2019+ or LocalDB | LocalDB ships with Visual Studio |
| Seq (optional) | Latest | Structured log viewer; skip for console-only logging |

---

## Local Setup

### 1. Clone the repository

```bash
git clone <repo-url>
cd atithi-suite
git checkout 001-hotel-booking-platform
```

### 2. Create the database

Open SQL Server Management Studio (or `sqlcmd`) and run the scripts in order:

```bash
# From repo root
sqlcmd -S localhost -E -i database/01-schema.sql
sqlcmd -S localhost -E -i database/02-indexes.sql
sqlcmd -S localhost -E -i database/03-stored-procs.sql
sqlcmd -S localhost -E -i database/04-seed.sql
```

> **LocalDB users**: replace `-S localhost` with `-S "(localdb)\MSSQLLocalDB"`.

### 3. Configure backend

Copy and edit the user secrets or `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=AtithiSuite;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Issuer": "AtithiSuite",
    "Audience": "AtithiSuiteClients",
    "SecretKey": "<generate-a-32+-char-secret>",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  },
  "Serilog": {
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "Seq", "Args": { "serverUrl": "http://localhost:5341" } }
    ]
  }
}
```

### 4. Run the API

```bash
cd AtithiSuite.API
dotnet restore
dotnet run
```

The API starts at **http://localhost:5000**.

### 5. Install and run the frontend

```bash
cd frontend
npm install
npm run dev
```

The frontend dev server starts at **http://localhost:5173** with Vite HMR.

---

## Key URLs

| Service | URL | Notes |
|---------|-----|-------|
| API (HTTP) | http://localhost:5000 | Base URL for all `/api/*` routes |
| Swagger UI | http://localhost:5000/swagger | Interactive API explorer (dev only) |
| Frontend | http://localhost:5173 | Vue 3 SPA (Vite dev server) |
| Seq (optional) | http://localhost:5341 | Structured log viewer |

---

## Seed Accounts

After running `04-seed.sql`, the following accounts are available:

| Role | Email | Password |
|------|-------|---------|
| Admin | admin@atithisuite.com | Admin@123 |
| Owner | owner@atithisuite.com | Owner@123 |
| Customer | customer@atithisuite.com | Customer@123 |

> Change all seed passwords before any production deployment.

---

## Running Tests

### Backend (xUnit)

```bash
cd AtithiSuite.API
dotnet test ../AtithiSuite.Tests/AtithiSuite.Tests.csproj --verbosity normal
```

### Frontend (Vitest)

```bash
cd frontend
npm run test
```

---

## Common Issues

| Problem | Fix |
|---------|-----|
| `SqlException: Cannot open database` | Confirm SQL Server is running and the connection string matches your instance |
| `401 Unauthorized` on all requests | JWT secret in `appsettings.json` must match the one used to sign tokens; restart API after changing |
| Vite proxy 502 | Ensure the API is running on port 5000 before starting `npm run dev`; check `vite.config.js` proxy target |
| `.sql` EmbeddedResource not found | Confirm all files under `Persistence/Sql/` have `Build Action = EmbeddedResource` in the `.csproj` |
| Refresh token cookie not sent | Browser must allow cookies for `localhost`; ensure `SameSite=None` is NOT set in dev (use `Strict`) |
