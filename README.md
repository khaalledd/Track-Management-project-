# MusicDistribution API

A Clean Architecture ASP.NET Core Web API for managing artists, tracks, and their distribution to digital service providers (DSPs) such as Spotify, Apple Music, and YouTube.

See [DECISIONS.md](DECISIONS.md) for the reasoning behind the security posture and the release-lifecycle rules, and for what is deliberately out of scope.

## Architecture

```
MusicDistribution.API             → Controllers, middleware, DI wiring, auth
MusicDistribution.Application      → Services, DTOs, validators, repository interfaces
MusicDistribution.Domain           → Entities and business rules (no external dependencies)
MusicDistribution.Infrastructure   → EF Core, repositories, migrations, seeding, JWT, hashing
MusicDistribution.UnitTests        → xUnit tests for the domain, services and validators
MusicDistribution.IntegrationTests → End-to-end tests over the real HTTP pipeline
```

Dependencies point inward: `API → Application → Domain`, with `Infrastructure` implementing interfaces defined in `Application`. Domain has no reference to EF Core, the database provider, or ASP.NET Core.

## Running the project

```
dotnet build
dotnet run --project MusicDistribution.API
```

Migrations are applied on startup, so no separate database step is needed. To apply them by hand instead:

```
dotnet ef database update `
    --project MusicDistribution.Infrastructure `
    --startup-project MusicDistribution.API
```

The database is SQLite, configured via `ConnectionStrings:DefaultConnection` in `MusicDistribution.API/appsettings.json` (a local `musicdistribution.db` file — no external database server required). On startup the app applies pending migrations and seeds sample artists, tracks, and DSPs automatically.

A browser-based client is expected to call the API from `http://localhost:5173` or `http://localhost:3000` (see `Cors:AllowedOrigins` in `appsettings.json`); add any other origin you need there.

## Domain model

- **Artist** → has many **Track**
- **Track** → has many **TrackDistribution**, has a `Status` (`Draft` → `Submitted` → `Distributed`)
- **Dsp** → has many **TrackDistribution**
- **TrackDistribution** → the join entity implementing the many-to-many relationship between `Track` and `Dsp`, with its own `Status` (`Pending`, `Live`, `Rejected`)

`Track.Status` and `TrackDistribution.Status` are intentionally separate: a track can be `Submitted` while individual DSP distributions are independently `Pending`, `Live`, or `Rejected`. Sending a track to a DSP (`/distribute`) is itself what "submitting" a `Draft` track means, so a `Draft` track moves to `Submitted` automatically as a side effect of its first distribution — no separate status call is required first.

`Distributed` is a claim about the outside world — it says the track actually reached a DSP — so it is guarded rather than freely settable:

```
Submitted ──┬── no deliveries ─────────────────── 409
            ├── every delivery Rejected ───────── 409
            └── ≥1 delivery Pending or Live ───── Distributed
```

Without that guard the status could be set on a track that had been sent nowhere, or whose every delivery had been refused — a record saying the release is live when nothing is.

## Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/login` | — | Exchange email and password for a JWT |
| POST | `/api/artists` | Admin | Create an artist |
| GET | `/api/artists` | — | List artists (paged) |
| GET | `/api/artists/{id}` | — | Get one artist |
| POST | `/api/tracks` | Admin | Create a track (`Draft` status) |
| GET | `/api/tracks` | — | List tracks (paged summary shape, with distribution count), filterable by `artistId`, `genre`, `status` |
| GET | `/api/tracks/{id}` | — | Get a track with full artist and per-DSP distribution details |
| PATCH | `/api/tracks/{id}/status` | Admin | Transition track status |
| POST | `/api/tracks/{id}/distribute` | Admin | Submit a track to one or more DSPs |
| GET | `/api/dsps` | — | List DSPs — the ids `/distribute` expects |

### Paging

The list endpoints take `page` and `pageSize` and return an envelope:

```json
{
  "items": [ ... ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 10,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

`totalCount` describes the filter, not the page. Out-of-range values are clamped rather than rejected — `pageSize` caps at 100, so no caller can pull the whole table in one request — and results are ordered by a tie-broken key so rows do not shift between pages.

Validation (via FluentValidation, auto-run on model binding) and business-rule violations (via a global exception-handling middleware) are returned as `application/problem+json` `ProblemDetails` responses carrying a `traceId`.

Only the domain's own refusals put their message in the response. `DomainException` marks a deliberate business-rule failure — "this track is already with that DSP" — and maps to `409`. Anything else reaching the middleware is a defect: the client gets fixed text plus the `traceId`, and the real exception goes to the log. Without that split, every internal `InvalidOperationException` that EF and LINQ throw would have been reported to the caller as a `409` carrying the framework's own message.

In development the generated OpenAPI document is served at `/openapi/v1.json`, including the bearer security scheme.

## Authentication

`POST /api/auth/login` exchanges an email and password for a JWT. Accounts live in the `UserAccounts` table with a unique index on the email address; passwords are stored as ASP.NET Core Identity PBKDF2-HMAC-SHA512 hashes (100,000 iterations, per-password salt, constant-time verification) and the seeder hashes through the same interface, so no code path ever writes a plain-text password. An unknown email and a wrong password both return an identical 401, so the endpoint cannot be used to discover which addresses exist.

Two accounts are seeded:

| Email | Password | Role |
|---|---|---|
| `admin@musicdistribution.local` | `Admin#2026` | `Admin` |
| `viewer@musicdistribution.local` | `Viewer#2026` | `Viewer` |

Every endpoint that changes state requires the `RequireAdmin` policy rather than a bare `[Authorize]`, so the role in the token is actually checked. The `Viewer` account exists to make that demonstrable: it authenticates successfully and still receives `403` on the write endpoints.

Token construction lives in `Infrastructure/Security` behind `IAccessTokenGenerator`, so the Application layer references no JWT package. The bearer handler pins `HmacSha256` instead of trusting the token's own `alg` header.

The signing key is **not** in `appsettings.json`. Local runs read it from `appsettings.Development.json`; any other environment must supply `Jwt:Key` via User Secrets, the `Jwt__Key` environment variable, or a secret store. `JwtOptionsValidator` fails startup — rather than the first login — if the key is missing or shorter than 256 bits.

```
dotnet user-secrets set "Jwt:Key" "<a long random value>" --project MusicDistribution.API
```

## Tests

```
dotnet test
```

91 tests, all green.

**51 unit tests** covering the release lifecycle on the `Track` aggregate, `UserAccount` invariants, `AuthService` against fakes, and the request validators.

**40 integration tests** running the real application through `WebApplicationFactory` — the real middleware, authentication handler and authorization policies — against a throwaway SQLite file per test class. These cover what unit tests cannot: that an anonymous write is a `401` and a `Viewer` write is a `403`, that a problem document is served as `application/problem+json` with a `traceId`, that a `Location` header actually resolves, and that consecutive pages do not repeat rows.

Every bug fixed in this repository has a regression test: the list endpoint reporting no distributions, a draft being rejected for distribution, the `Location` header pointing at the wrong action, and a partial delivery surviving a rejected request.
