# Music Distribution — full-stack

A track management system for a music distribution company: artists, their tracks,
and the delivery of those tracks to DSPs (Spotify, Apple Music, YouTube).

- **Backend** — Clean Architecture ASP.NET Core Web API, EF Core, JWT auth, 90 tests.
- **Frontend** — Angular 20 SPA consuming that API.

See **[DECISIONS.md](DECISIONS.md)** for the AI-usage disclosure, the security
issues found and fixed, and the reasoning behind the lifecycle rules.

---

## Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 10.0+ | `dotnet --version` |
| Node.js | 20.19+ or 22.12+ | `node --version` |

No database server needed — SQLite runs from a local file.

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
run — there is no separate setup step.

Sign in with `admin@musicdistribution.local` / `Admin#2026` to see the write
actions, or `viewer@musicdistribution.local` / `Viewer#2026` to see them refused
with a 403.

> **Note:** do not place this repository in a path containing `#`. Angular's
> Vite-based dev server addresses modules by absolute path, and `#` is the URL
> fragment delimiter — the path truncates and nothing loads. `ng build` is
> unaffected, which makes it easy to misdiagnose.

## Testing

```bash
dotnet test                      # backend
cd frontend && npm run build     # frontend type-check + production build
```

```
Passed! - Failed: 0, Passed: 50, Skipped: 0, Total: 50 - MusicDistribution.UnitTests
Passed! - Failed: 0, Passed: 40, Skipped: 0, Total: 40 - MusicDistribution.IntegrationTests
```

**90 tests · 90 passed · 0 failed · 0 skipped.**

**50 unit tests** on the `Track` lifecycle, `UserAccount` invariants, `AuthService`
against fakes, and the validators. **40 integration tests** running the real
application through `WebApplicationFactory` — real middleware, authentication
handler and authorization policies — against a throwaway SQLite file per test
class, covering what unit tests cannot: an anonymous write is `401`, a `Viewer`
write is `403`, problem documents carry a `traceId`, and consecutive pages do not
repeat rows. Every bug fixed in this repository has a regression test.

> Stop the API before running `dotnet test` — a running instance locks the DLLs,
> and the build fails while still exiting `0`.

---

## Architecture

Dependencies point inward: `API → Application → Domain`, with `Infrastructure`
implementing interfaces defined in `Application`. Domain references no EF Core, no
database provider and no ASP.NET Core.

```
Angular :4200  ──proxy /api──▶  API :5176
                                  │
                             Application          ← services, DTOs, validators
                                  │
                               Domain             ← entities, business rules
                                  ▲
                           Infrastructure         ← EF Core, repositories, JWT
```

Business rules live on the `Track` aggregate rather than in controllers or
services, so there is one place to read them and one place they can be violated.

### Technology stack

**Backend** — .NET 10 · ASP.NET Core Web API · EF Core + SQLite · JWT bearer with
role-based policy · ASP.NET Core Identity `PasswordHasher<T>` (PBKDF2-HMAC-SHA512)
· FluentValidation · `Microsoft.AspNetCore.OpenApi` · xUnit.

**Frontend** — Angular 20 (standalone components, signals, new control flow) ·
TypeScript 5.9 strict · `@angular/build` (esbuild + Vite) · lazy-loaded routes ·
`HttpClient` with a functional auth interceptor · plain CSS custom properties ·
self-hosted Inter.

No state-management library and no component library. The design system is ~500
lines of CSS custom properties in `frontend/src/styles.css`.

### Project structure

```
MusicDistribution.API/               Controllers, middleware, DI wiring, auth
MusicDistribution.Application/       Services, DTOs, validators, interfaces
MusicDistribution.Domain/            Entities and business rules
MusicDistribution.Infrastructure/    EF Core, repositories, migrations, seeding, JWT
MusicDistribution.UnitTests/         Domain, services, validators
MusicDistribution.IntegrationTests/  End-to-end over the real HTTP pipeline
frontend/                            Angular 20 SPA
  src/app/core/                        API client, types, auth store, interceptor
  src/app/shared/                      Icons, badges, artwork, dialog, notices
  src/app/layout/                      Sidebar shell
  src/app/features/                    tracks · artists · dsps · auth
  proxy.conf.json                      Routes /api → localhost:5176
```

---

## Database and migrations

SQLite, configured by `ConnectionStrings:DefaultConnection` — a local
`musicdistribution.db` file. **Migrations and seeding run automatically on
startup.**

To apply them manually instead:

```bash
# on a fresh clone, restore first — dotnet ef reads the restored assets file
# and fails with NETSDK1004 without it
dotnet restore

# if the tool is missing: dotnet tool install --global dotnet-ef
dotnet ef database update \
    --project MusicDistribution.Infrastructure --startup-project MusicDistribution.API

# add a migration
dotnet ef migrations add <Name> \
    --project MusicDistribution.Infrastructure --startup-project MusicDistribution.API
```

Migrations create the schema only. Seed data is inserted by the application on
startup, so run the API at least once to get the sample catalogue.

To reset, delete `MusicDistribution.API/musicdistribution.db` and restart.

**Seeded data** — 4 artists, 10 tracks across six genres and all three statuses, 3
DSPs, with deliveries in `Pending`, `Live` and `Rejected`. Open `Night Drive`: live
on Spotify and Apple Music, rejected by YouTube — the case showing that track
status and delivery status are independent.

## Frontend

```bash
cd frontend
npm install
npm start          # http://localhost:4200
npm run build      # production build into dist/
```

The API must be running. `proxy.conf.json` forwards `/api` to
`http://localhost:5176`, so the browser stays on one origin and CORS is not
exercised in development.

**Track list** — every track with artwork, title, ISRC, artist, genre, release
date, status and DSP count. Filters by status, genre and artist live in the query
string (`?status=&genre=&artistId=&page=`), so a filtered view is linkable and
survives the back button. Paged 20 at a time, with loading, empty and error states.

**Track detail** — full metadata, the per-DSP delivery list with each delivery's
status and submission date, and an overall "N of M DSPs live" summary. Admins can
send the track to DSPs and move it through its lifecycle; transitions the domain
would refuse are not offered, and the reason is shown instead.

**Artists** and **DSPs** — reference views; an artist links to the catalogue
filtered to them.

Browsing is anonymous. `Admin` sees the write controls; a `Viewer` sees an
explanation that the API answers those actions with 403. Artwork is generated from
each ISRC, since the domain has none.

### CORS

Origins come from `Cors:AllowedOrigins` in `MusicDistribution.API/appsettings.json`
— `http://localhost:4200`, `5173` and `3000`. `AllowAnyOrigin` is deliberately not
used: it cannot be combined with credentials, and would let any site drive the API
with a signed-in user's token.

---

## Authentication

`POST /api/auth/login` exchanges an email and password for a JWT.

| Email | Password | Role |
|---|---|---|
| `admin@musicdistribution.local` | `Admin#2026` | `Admin` |
| `viewer@musicdistribution.local` | `Viewer#2026` | `Viewer` |

These are development fixtures. The `Viewer` exists so the authorization policy has
something to refuse — it authenticates successfully and still receives `403` on
every write.

### Obtaining a token

In the UI, click **Sign in** — both accounts are listed on the form. By request:

```bash
# returns { "token": "eyJhbGciOiJIUzI1NiIs...", "expiresAt", "email", "role" }
curl -X POST http://localhost:5176/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@musicdistribution.local","password":"Admin#2026"}'

# then send it as a bearer token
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

> **The committed development key.** The JWT signing key in
> `appsettings.Development.json` is a **development-only key**, included to make
> the assessment runnable immediately after cloning. It is not a real or production
> credential.
>
> Production deployments should supply the key through a secret manager,
> environment configuration, or user-secrets, and **must not use the committed
> development key**. No production path depends on it — `appsettings.json` contains
> no key and there is no fallback default in code, so the application refuses to
> start without one.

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
| GET | `/api/tracks/{id}` | — | Get a track with artist and per-DSP distributions |
| PATCH | `/api/tracks/{id}/status` | Admin | Transition a track's status |
| POST | `/api/tracks/{id}/distribute` | Admin | Submit a track to one or more DSPs |
| GET | `/api/dsps` | — | List DSPs — the ids `/distribute` expects |

**OpenAPI** — in Development the document is served at
`http://localhost:5176/openapi/v1.json`, including the bearer security scheme. It
is not exposed outside Development.

### Domain model

- **Artist** → has many **Track**
- **Track** → has many **TrackDistribution**, with a `Status` (`Draft` → `Submitted` → `Distributed`)
- **Dsp** → has many **TrackDistribution**
- **TrackDistribution** → the join entity, with its own `Status` (`Pending`, `Live`, `Rejected`)

The two statuses are intentionally separate: a track can be `Submitted` while
deliveries are independently `Pending`, `Live` or `Rejected`. Sending a track to a
DSP is what "submitting" a `Draft` means, so a `Draft` moves to `Submitted`
automatically on its first distribution. `Distributed` is a claim about the outside
world, so it is guarded:

```
Submitted ──┬── no deliveries ─────────────────── 409
            ├── every delivery Rejected ───────── 409
            └── ≥1 delivery Pending or Live ───── Distributed
```

### Paging and errors

List endpoints take `page` and `pageSize` and return
`{ items, page, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage }`.
`totalCount` describes the filter, not the page. Out-of-range values are clamped
rather than rejected, `pageSize` caps at 100, and results use a tie-broken sort so
rows do not shift between pages.

Validation failures and business-rule violations return
`application/problem+json` with a `traceId`. Only the domain's own refusals put
their message in the response — `DomainException` maps to `409`; anything else is a
defect, so the client gets fixed text and the real exception goes to the log.
