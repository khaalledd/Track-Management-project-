# Music Distribution — full-stack

A track management system for a music distribution company: artists, their tracks,
and the delivery of those tracks to digital service providers (DSPs) such as
Spotify, Apple Music and YouTube.

- **Backend** — Clean Architecture ASP.NET Core Web API with EF Core, JWT auth and 90 tests.
- **Frontend** — Angular 20 single-page application consuming that API.

See **[DECISIONS.md](DECISIONS.md)** for the AI-usage disclosure, the security
issues found and fixed, and the reasoning behind the release-lifecycle rules.

---

## Table of contents

- [Architecture](#architecture)
- [Technology stack](#technology-stack)
- [Project structure](#project-structure)
- [Prerequisites](#prerequisites)
- [Quick start](#quick-start)
- [Backend](#backend)
- [Database and migrations](#database-and-migrations)
- [Frontend](#frontend)
- [Authentication](#authentication)
- [API endpoints](#api-endpoints)
- [OpenAPI](#openapi)
- [Testing](#testing)

---

## Architecture

Dependencies point inward: `API → Application → Domain`, with `Infrastructure`
implementing interfaces defined in `Application`. The Domain project references no
EF Core, no database provider and no ASP.NET Core.

```
┌─────────────┐     ┌──────────────────────────────────────────┐
│  Angular    │────▶│  MusicDistribution.API                   │
│  :4200      │     │    Controllers · middleware · auth        │
└─────────────┘     └────────────────────┬─────────────────────┘
   proxy /api                            │
   ──▶ :5176            ┌────────────────▼─────────────────┐
                        │  Application                     │
                        │    Services · DTOs · validators  │
                        └────────────────┬─────────────────┘
                                         │
              ┌──────────────────────────▼──────────┐
              │  Domain — entities, business rules  │
              └─────────────────────────────────────┘
                                         ▲
              ┌──────────────────────────┴──────────┐
              │  Infrastructure                     │
              │    EF Core · repositories · JWT     │
              └─────────────────────────────────────┘
```

The business rules live on the `Track` aggregate rather than in controllers or
services, so there is one place to read them and one place they can be violated.

## Technology stack

**Backend**

| | |
|---|---|
| Runtime | .NET 10 |
| Framework | ASP.NET Core Web API (controllers) |
| Data | EF Core + SQLite (`Microsoft.EntityFrameworkCore.Sqlite`) |
| Auth | JWT bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), role-based policy |
| Hashing | ASP.NET Core Identity `PasswordHasher<T>` — PBKDF2-HMAC-SHA512 |
| Validation | FluentValidation with auto-validation on model binding |
| Docs | `Microsoft.AspNetCore.OpenApi` |
| Tests | xUnit, `WebApplicationFactory` for integration |

**Frontend**

| | |
|---|---|
| Framework | Angular 20 (standalone components, signals, new control flow) |
| Language | TypeScript 5.9, strict mode |
| Build | `@angular/build` (esbuild + Vite dev server) |
| Routing | `@angular/router` with lazy-loaded routes |
| HTTP | `HttpClient` with a functional auth interceptor |
| Styling | Plain CSS with custom properties — no UI framework |
| Fonts | `@fontsource-variable/inter`, self-hosted |

There is no state-management library and no component library. The design system is
~500 lines of CSS custom properties in `frontend/src/styles.css`.

## Project structure

```
MusicDistribution/
├── MusicDistribution.API/               Controllers, middleware, DI wiring, auth
├── MusicDistribution.Application/       Services, DTOs, validators, interfaces
├── MusicDistribution.Domain/            Entities and business rules
├── MusicDistribution.Infrastructure/    EF Core, repositories, migrations, seeding, JWT
├── MusicDistribution.UnitTests/         xUnit tests for domain, services, validators
├── MusicDistribution.IntegrationTests/  End-to-end tests over the real HTTP pipeline
├── frontend/                            Angular 20 SPA
│   ├── src/app/core/                      API client, types, auth store, interceptor
│   ├── src/app/shared/                    Icons, badges, artwork, dialog, notices
│   ├── src/app/layout/                    Sidebar shell
│   ├── src/app/features/                  tracks · artists · dsps · auth
│   ├── src/styles.css                     Design tokens
│   └── proxy.conf.json                    Routes /api → localhost:5176
├── stitch_sonicdistro_dashboard/        Supplied design reference
├── DECISIONS.md
└── README.md
```

> **Note on paths:** do not place this repository in a directory containing `#`.
> Angular's Vite-based dev server addresses modules by absolute path, and `#` is the
> URL fragment delimiter — the path truncates and nothing loads. `ng build` is
> unaffected, which makes it easy to misdiagnose. See `frontend/README.md`.

## Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 10.0+ | `dotnet --version` |
| Node.js | 20.19+ or 22.12+ | `node --version` |
| npm | 10+ | `npm --version` |

No database server is required — SQLite runs from a local file.

## Quick start

Two terminals from the repository root.

```bash
# Terminal 1 — API on http://localhost:5176
dotnet run --project MusicDistribution.API --launch-profile http
```

```bash
# Terminal 2 — UI on http://localhost:4200
cd frontend
npm install
npm start
```

Open **http://localhost:4200**. Migrations apply and the database seeds on first
run, so there is no separate setup step.

---

## Backend

### Restore and build

```bash
dotnet restore
dotnet build
```

### Run

```bash
dotnet run --project MusicDistribution.API --launch-profile http
```

Serves `http://localhost:5176`. The `https` profile additionally serves
`https://localhost:7248`:

```bash
dotnet run --project MusicDistribution.API --launch-profile https
```

### CORS

The browser client's origin must be named in `Cors:AllowedOrigins` in
`MusicDistribution.API/appsettings.json`:

```json
"Cors": {
  "AllowedOrigins": [
    "http://localhost:4200",
    "http://localhost:5173",
    "http://localhost:3000"
  ]
}
```

`AllowAnyOrigin` is deliberately not used — it cannot be combined with credentials,
and it would let any site drive the API with a signed-in user's token. Add any
other origin you need to that list.

## Database and migrations

SQLite, configured by `ConnectionStrings:DefaultConnection` — a local
`musicdistribution.db` file.

**Migrations are applied automatically on startup**, along with seeding. Nothing
needs to be run by hand.

To apply them manually instead:

```bash
dotnet ef database update \
    --project MusicDistribution.Infrastructure \
    --startup-project MusicDistribution.API
```

To add a migration:

```bash
dotnet ef migrations add <Name> \
    --project MusicDistribution.Infrastructure \
    --startup-project MusicDistribution.API
```

If `dotnet ef` is not installed:

```bash
dotnet tool install --global dotnet-ef
```

To reset the database, delete `MusicDistribution.API/musicdistribution.db` and
restart the API.

### Seeded data

| | |
|---|---|
| Artists | 4 — The Midnight (US), Nova Lane (UK), Cairo Lights (EG), Arctic Echo (CA) |
| Tracks | 10 across Synthwave, Electronic, Pop, Arabic Pop, Rock and Indie, in all three statuses |
| DSPs | 3 — Spotify, Apple Music, YouTube |
| Deliveries | Spread across DSPs with `Pending`, `Live` and `Rejected` verdicts |

`Night Drive` is the track worth opening: live on Spotify and Apple Music, rejected
by YouTube — the case that shows track status and delivery status are independent.

---

## Frontend

An **Angular 20** SPA in `frontend/`.

### Setup

```bash
cd frontend
npm install
```

### Run

```bash
npm start          # ng serve — http://localhost:4200
```

The API must be running. `proxy.conf.json` forwards `/api` to
`http://localhost:5176`, so the browser stays on a single origin and CORS is not
exercised during development.

### Build

```bash
npm run build      # production build into dist/
```

### Features

**Track list** (`/tracks`)

- Every track with artwork, title, ISRC, artist, genre, release date, status and DSP count
- Filter by status (All / Draft / Submitted / Distributed), by genre, and by artist
- Filters live in the query string (`?status=&genre=&artistId=&page=`), so a filtered view is linkable and survives the back button
- Paging, 20 per page
- Loading skeletons, empty state, and error state

**Track detail** (`/tracks/:id`)

- Full metadata: title, artist, ISRC, genre, release date, current status
- **Per-DSP distribution list** with each delivery's status and submission date
- An overall "N of M DSPs live" summary
- Admin only: send to one or more DSPs, and move the track through its lifecycle. Transitions the domain would refuse are not offered, and the reason is shown instead

**Artists** (`/artists`) and **DSPs** (`/dsps`) — reference views. An artist links
through to the catalogue filtered to them.

**Auth** — browsing is anonymous. Signing in as `Admin` reveals the write controls;
a `Viewer` sees an explanation that the API answers those actions with 403.

Track artwork is generated deterministically from each ISRC — the domain has no
artwork, and this avoids depending on the network to render.

---

## Authentication

`POST /api/auth/login` exchanges an email and password for a JWT.

### Seeded credentials

| Email | Password | Role |
|---|---|---|
| `admin@musicdistribution.local` | `Admin#2026` | `Admin` |
| `viewer@musicdistribution.local` | `Viewer#2026` | `Viewer` |

These are development fixtures. The `Viewer` exists so the authorization policy has
something to refuse: it authenticates successfully and still receives `403` on
every write.

### Obtaining a token

In the UI, click **Sign in** — both accounts are listed on the form.

By request:

```bash
curl -X POST http://localhost:5176/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@musicdistribution.local","password":"Admin#2026"}'
```

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2026-08-15T13:30:00Z",
  "email": "admin@musicdistribution.local",
  "role": "Admin"
}
```

Send it as a bearer token:

```bash
curl -X POST http://localhost:5176/api/tracks/6/distribute \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <token>" \
  -d '{"dspIds":[1,2]}'
```

### The signing key

**Not** in `appsettings.json`. Local runs read it from
`appsettings.Development.json`; any other environment must supply `Jwt:Key` via
User Secrets, the `Jwt__Key` environment variable, or a secret store:

```bash
dotnet user-secrets set "Jwt:Key" "<a long random value>" --project MusicDistribution.API
```

> **Note on the committed development key**
>
> The JWT signing key in `appsettings.Development.json` is a **development-only
> key**, included to make the assessment runnable immediately after cloning the
> repository. It is not a real or production credential.
>
> Production deployments should provide the signing key through a secret
> manager, environment configuration, or user-secrets, and **must not use the
> committed development key**. No production configuration path depends on it —
> `appsettings.json` contains no key and there is no fallback default in code.

`JwtOptionsValidator` fails startup — rather than the first login — if the key is
missing or shorter than 256 bits. There is no fallback default: a committed
fallback secret is equivalent to no signature at all.

Every state-changing endpoint requires the `RequireAdmin` policy rather than a bare
`[Authorize]`, so the role in the token is actually checked. The bearer handler
pins `HmacSha256` instead of trusting the token's own `alg` header.

---

## API endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/login` | — | Exchange email and password for a JWT |
| POST | `/api/artists` | Admin | Create an artist |
| GET | `/api/artists` | — | List artists (paged) |
| GET | `/api/artists/{id}` | — | Get one artist |
| POST | `/api/tracks` | Admin | Create a track (starts as `Draft`) |
| GET | `/api/tracks` | — | List tracks (paged), filterable by `artistId`, `genre`, `status` |
| GET | `/api/tracks/{id}` | — | Get a track with artist and per-DSP distribution details |
| PATCH | `/api/tracks/{id}/status` | Admin | Transition a track's status |
| POST | `/api/tracks/{id}/distribute` | Admin | Submit a track to one or more DSPs |
| GET | `/api/dsps` | — | List DSPs — the ids `/distribute` expects |

### Domain model

- **Artist** → has many **Track**
- **Track** → has many **TrackDistribution**, with a `Status` (`Draft` → `Submitted` → `Distributed`)
- **Dsp** → has many **TrackDistribution**
- **TrackDistribution** → the join entity, with its own `Status` (`Pending`, `Live`, `Rejected`)

`Track.Status` and `TrackDistribution.Status` are intentionally separate: a track
can be `Submitted` while individual deliveries are independently `Pending`, `Live`
or `Rejected`. Sending a track to a DSP is itself what "submitting" a `Draft`
means, so a `Draft` moves to `Submitted` automatically on its first distribution.

`Distributed` is a claim about the outside world, so it is guarded:

```
Submitted ──┬── no deliveries ─────────────────── 409
            ├── every delivery Rejected ───────── 409
            └── ≥1 delivery Pending or Live ───── Distributed
```

### Paging

List endpoints take `page` and `pageSize` and return an envelope:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 10,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

`totalCount` describes the filter, not the page. Out-of-range values are clamped
rather than rejected — `pageSize` caps at 100 — and results are ordered by a
tie-broken key so rows do not shift between pages.

### Errors

Validation failures and business-rule violations return
`application/problem+json` with a `traceId`. Only the domain's own refusals put
their message in the response: `DomainException` means a deliberate business-rule
failure and maps to `409`. Anything else reaching the middleware is a defect — the
client gets fixed text plus the `traceId`, and the real exception goes to the log.

## OpenAPI

In Development the generated document is served at:

```
http://localhost:5176/openapi/v1.json
```

It includes the bearer security scheme. It is **not** exposed outside Development —
the document is a complete map of every endpoint and the shapes each accepts.

---

## Testing

### Backend

```bash
dotnet test
```

```
Passed! - Failed: 0, Passed: 50, Skipped: 0, Total: 50 - MusicDistribution.UnitTests
Passed! - Failed: 0, Passed: 40, Skipped: 0, Total: 40 - MusicDistribution.IntegrationTests
```

**90 tests · 90 passed · 0 failed · 0 skipped.**

**50 unit tests** covering the release lifecycle on the `Track` aggregate,
`UserAccount` invariants, `AuthService` against fakes, and the request validators.

**40 integration tests** running the real application through
`WebApplicationFactory` — real middleware, authentication handler and authorization
policies — against a throwaway SQLite file per test class. These cover what unit
tests cannot: that an anonymous write is `401` and a `Viewer` write is `403`, that a
problem document is served as `application/problem+json` with a `traceId`, that a
`Location` header actually resolves, that a rejected distribute leaves nothing
behind, and that consecutive pages do not repeat rows.

Every bug fixed in this repository has a regression test.

Run one project at a time:

```bash
dotnet test MusicDistribution.UnitTests
dotnet test MusicDistribution.IntegrationTests
```

### Frontend

```bash
cd frontend
npm run build      # type-checks and produces a production build
```
