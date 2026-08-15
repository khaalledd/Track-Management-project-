# MusicDistribution API

A Clean Architecture ASP.NET Core Web API for managing artists, tracks, and their distribution to digital service providers (DSPs) such as Spotify, Apple Music, and YouTube.

## Architecture

```
MusicDistribution.API             → Controllers, middleware, DI wiring, auth
MusicDistribution.Application      → Services, DTOs, validators, repository interfaces
MusicDistribution.Domain           → Entities and business rules (no external dependencies)
MusicDistribution.Infrastructure   → EF Core, repositories, migrations, seeding
```

Dependencies point inward: `API → Application → Domain`, with `Infrastructure` implementing interfaces defined in `Application`. Domain has no reference to EF Core, the database provider, or ASP.NET Core.

## Running the project

```
dotnet build

dotnet ef database update `
    --project MusicDistribution.Infrastructure `
    --startup-project MusicDistribution.API

dotnet run --project MusicDistribution.API
```

The database is SQLite, configured via `ConnectionStrings:DefaultConnection` in `MusicDistribution.API/appsettings.json` (a local `musicdistribution.db` file — no external database server required). On startup the app applies pending migrations and seeds sample artists, tracks, and DSPs automatically.

A browser-based client is expected to call the API from `http://localhost:5173` or `http://localhost:3000` (see `Cors:AllowedOrigins` in `appsettings.json`); add any other origin you need there.

## Domain model

- **Artist** → has many **Track**
- **Track** → has many **TrackDistribution**, has a `Status` (`Draft` → `Submitted` → `Distributed`)
- **Dsp** → has many **TrackDistribution**
- **TrackDistribution** → the join entity implementing the many-to-many relationship between `Track` and `Dsp`, with its own `Status` (`Pending`, `Live`, `Rejected`)

`Track.Status` and `TrackDistribution.Status` are intentionally separate: a track can be `Submitted` while individual DSP distributions are independently `Pending`, `Live`, or `Rejected`. Sending a track to a DSP (`/distribute`) is itself what "submitting" a `Draft` track means, so a `Draft` track moves to `Submitted` automatically as a side effect of its first distribution — no separate status call is required first.

## Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/login` | — | Issues a JWT for demo credentials |
| POST | `/api/artists` | JWT | Create an artist |
| GET | `/api/artists` | — | List artists |
| POST | `/api/tracks` | JWT | Create a track (`Draft` status) |
| GET | `/api/tracks` | — | List tracks (summary shape, with distribution count), filterable by `artistId`, `genre`, `status` |
| GET | `/api/tracks/{id}` | — | Get a track with full artist and per-DSP distribution details |
| PATCH | `/api/tracks/{id}/status` | JWT | Transition track status |
| POST | `/api/tracks/{id}/distribute` | JWT | Submit a track to one or more DSPs |

Validation (via FluentValidation, auto-run on model binding) and business-rule violations (via a global exception-handling middleware) are returned as RFC 9110-style `ProblemDetails` responses.

## Authentication

Authentication is implemented with JWT for demonstration purposes. Production authentication would integrate with an identity provider/user store and would never hard-code credentials or secrets.

The demo login (`POST /api/auth/login`) accepts a single hard-coded credential pair (see `AuthService`) purely to obtain a token for exercising the JWT-protected endpoints above. The JWT signing key in `appsettings.json` is likewise a placeholder — a real deployment would source it from environment variables, User Secrets, Azure Key Vault, AWS Secrets Manager, or similar, never from a committed config file.
