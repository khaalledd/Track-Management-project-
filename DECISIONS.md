# Decisions

Why this codebase does what it does, in the two areas where the answer is not obvious from reading it: the security posture, and the business rules on the release lifecycle.

Every rule below is enforced in the domain and covered by a test. Where something is deliberately *not* implemented, it is listed at the end rather than left to be discovered.

---

## 1. Security

### Credentials are stored, not compared

Login originally matched an email and password against two string literals. Accounts now live in a `UserAccounts` table with a unique index on the email address.

Passwords are hashed with ASP.NET Core Identity's `PasswordHasher<T>` — PBKDF2-HMAC-SHA512, 100,000 iterations, a per-password salt, and a constant-time comparison on verify. Hand-rolling any of that is the classic way to get it subtly wrong, so the only code written here is the adapter to the Application-layer interface.

The seeder hashes through that same `IPasswordHasher`. There is no privileged path that writes a plain-text password, which is checkable: the seeded passwords do not appear anywhere in the database file.

### A failed login says as little as possible

An unknown email and a wrong password return the same `401` with the same body. Distinguishing them turns the login endpoint into a way to discover which addresses have accounts.

For the same reason, `LoginRequestValidator` checks only that the password is present. A minimum-length rule would reject some passwords before the hash comparison and tell the caller something about what is on file.

### The role is enforced, not merely issued

The original code wrote `ClaimTypes.Role = "Admin"` into every token and then protected endpoints with a bare `[Authorize]`. Any authenticated caller could distribute a track.

Writes now require a named policy:

```csharp
options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
    policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));
```

A second role exists specifically so the policy has something to refuse. `viewer@musicdistribution.local` authenticates successfully and still receives `403` on every write. A policy that no seeded account can fail is a policy nobody has tested.

Reads stay anonymous: a catalogue browser has to render before anyone signs in.

### The signing key is not in the repository

`appsettings.json` contains no key. Local runs read one from `appsettings.Development.json`; anything else must supply `Jwt:Key` via user-secrets, the `Jwt__Key` environment variable, or a secret store.

`JwtOptionsValidator` runs at startup with `ValidateOnStart()` and fails the boot — not the first login — when the key is missing or under 256 bits. A signing key problem that only appears when someone tries to log in is a much worse failure than the application refusing to start.

There is no fallback default. A committed fallback secret is equivalent to no signature at all, because anyone with the repository can mint valid tokens.

### The token's own header does not decide how it is verified

The bearer handler pins the algorithm:

```csharp
ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
```

Without this, verification is driven by the `alg` header of the token being verified — a value the attacker supplies.

### Token construction is infrastructure

`AuthService` asks `IAccessTokenGenerator` for a token. The implementation lives in `Infrastructure/Security`. The Application project references no JWT package and no `IConfiguration`; it states what it needs, and the outer layer decides that "a token" means a signed JWT.

### Errors do not narrate the internals

The exception middleware used to put `exception.Message` into every response. Unexpected failures now return fixed text plus a `traceId`, and the real exception goes to the log at `Error`.

Fixing only the `500` branch would have missed most of it. `InvalidOperationException` mapped to `409` *with its message*, and EF and LINQ throw that type routinely for their own reasons — so an internal failure was reported to the caller as a business-rule violation carrying framework text, which can include SQL, connection details, or paths.

The fix is a type that means "the domain said no on purpose":

```csharp
public class DomainException : InvalidOperationException
```

Only `DomainException` surfaces its message. It derives from `InvalidOperationException` so existing catch sites keep working, and anything else reaching the middleware is treated as a defect.

### CORS names its origins

Nothing was registered, so a browser client on another port could not call the API at all. Origins now come from `Cors:AllowedOrigins`.

`AllowAnyOrigin` is deliberately avoided: it cannot be combined with credentials, and it would let any site on the internet drive the API with a signed-in user's token.

### Other hardening

| Change | Reason |
|---|---|
| `Microsoft.AspNetCore.OpenApi` 10.0.8 → 10.0.11 | 10.0.8 pulled `Microsoft.OpenApi` 2.0.0, carrying GHSA-v5pm-xwqc-g5wc |
| OpenAPI document served only in Development | The document is a complete map of every endpoint and the shapes it accepts |
| Emails normalised to lowercase on write and on lookup | Otherwise account matching depends on the database collation |
| Token lifetime capped at 24 hours, default 60 minutes | There is no revocation story, so a stolen token is usable for exactly this long |

---

## 2. Business rules

The rules live on the `Track` aggregate, not in controllers or services. A track's status and its per-DSP deliveries can only be changed through methods on the entity, so there is one place to read them and one place they can be violated.

### The lifecycle

```
Draft ──────────► Submitted ──────────► Distributed
        submit                 deliver
```

- **Nothing returns to `Draft`.** Once a track has been submitted it has left the building, and a status that could be rewound would not mean anything.
- **`Distributed` is terminal.** No transition leaves it.
- **Re-applying the current status is a no-op**, so `PATCH` is idempotent — a retried request after a dropped response does not fail.

### Distributing a draft submits it

`POST /api/tracks/{id}/distribute` on a `Draft` track creates the deliveries *and* moves the track to `Submitted`.

Sending a track to a DSP is what submitting it means. Requiring a separate `PATCH` first would make the caller state the same intent twice, and leaves a window where a track has deliveries but claims to be a draft.

### `Distributed` requires something to actually be out there

This is the rule most worth stating, because the status is a claim about the outside world.

```
Submitted ──┬── no deliveries ─────────────────── 409
            ├── every delivery Rejected ───────── 409
            └── ≥1 delivery Pending or Live ───── Distributed
```

```csharp
var hasValidDistribution = _distributions.Any(
    d => d.Status == DistributionStatus.Pending ||
         d.Status == DistributionStatus.Live);
```

Written in the positive form rather than as `!= Rejected` so the rule reads as what it is: something has to have reached a DSP. Without it, a track that was sent nowhere — or whose every delivery was refused — could be recorded as distributed. That is a database saying a release is live when nothing is.

`MarkAsDistributed()` was removed rather than left in place. It set the status without checking deliveries, so it was an unguarded second door to `Distributed`. Nothing outside the seeder called it, but a rule with a bypass beside it is one refactor away from not being a rule. The seeder now produces its distributed tracks the same way a caller must — add deliveries, record each DSP's verdict, then move the status — which makes the seed data evidence the rule is satisfiable rather than an exception to it.

### One track reaches a DSP once

Enforced twice, on purpose: in the aggregate, so the caller gets a `409` explaining the problem, and by a unique index on `(TrackId, DspId)`, so a race between two requests cannot produce a duplicate the in-memory check missed.

### Distribution is all-or-nothing

A request naming three DSPs where one is already delivered fails entirely. `SaveChangesAsync` is called after the whole loop, so a rejected request leaves no partial state — verified by a test that counts the deliveries afterwards.

### Track status and delivery status are separate fields

A track can be `Submitted` while its individual deliveries are independently `Pending`, `Live`, or `Rejected`. Collapsing them would lose the case that matters most: a release that went to three DSPs, went live on two, and was refused by the third.

### Data integrity

| Rule | Where |
|---|---|
| ISRC unique across the catalogue | Unique index, plus a pre-check that returns `409` rather than a database error |
| ISRC is 12 characters in the standard form | `CreateTrackRequestValidator` |
| A track must reference a real artist | Checked before insert, `404` if not |
| A delivery must reference a real DSP | Checked before insert, listing the missing ids |

---

## 3. Correctness fixes worth recording

These were defects, not design choices, but each one changed observable behaviour.

| Defect | Effect |
|---|---|
| The list endpoint mapped from an un-included navigation property | Every track reported `distributions: []` while the detail endpoint showed several. No error — just wrong data |
| `CreatedAtAction` named an action with no `id` parameter | The `201` `Location` header pointed at the collection, not the new resource |
| Genre filtering compared with `==` | Worked on SQL Server's case-insensitive collation; would have silently returned nothing on SQLite |
| `GetById` returned an ad-hoc `{ message }` object | Two different error shapes for one status code |
| `Response.ContentType` set before `WriteAsJsonAsync` | Problem documents went out labelled `application/json` |
| List ordering had no tie-breaker | Under a non-deterministic sort, a client paging through could see one row twice and another never |

The last three were found by tests rather than by reading — two by the integration suite, one by a manual check *after* the suite was green, because the existing test exercised the write path and the broken one was the read.

---

## 4. Deliberately not implemented

Listed so the gaps read as decisions rather than oversights.

- **No refresh tokens or revocation.** Tokens are short-lived instead. Revocation needs a store and an eviction policy, which is a larger design than this exercise.
- **No DSP callback endpoint.** A delivery's status can be set in the domain (`MarkLive`, `Reject`) but nothing exposes it over HTTP, because a real integration would authenticate the DSP's callback rather than trust an open endpoint. The integration tests set these directly on the database for that reason.
- **No takedowns.** Removing a live release is a different lifecycle, not a status change, and the current rules deliberately refuse to fake it by reverting to `Draft`.
- **No rate limiting on login.** The right layer for that is the gateway, not the application.
- **SQLite, not SQL Server.** The project is meant to be cloned and run. The original connection string needed a local `SQLEXPRESS` instance and Windows authentication, so it only ran on the machine it was written on.
- **Seeded accounts have published passwords.** They are development fixtures. Any real deployment supplies its own `Jwt:Key` and its own accounts; the application refuses to start without the former.

---

## 5. Verification

90 tests, all green.

**50 unit tests** on the aggregate's lifecycle rules, `UserAccount` invariants, `AuthService` against hand-rolled fakes, and the validators.

**40 integration tests** booting the real application through `WebApplicationFactory` — real middleware, real authentication handler, real authorization policies — against a throwaway SQLite file per test class. These cover what unit tests structurally cannot: that an anonymous write is `401` and a `Viewer` write is `403`, that the old hard-coded credentials no longer authenticate, that a `Location` header resolves, that a rejected distribute leaves nothing behind, and that consecutive pages do not repeat rows.

Every defect in section 3 has a regression test.
