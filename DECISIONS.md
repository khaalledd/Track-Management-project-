# Decisions

This file answers the three questions from Task 3 directly, in order. The
supporting detail — business rules, remaining fixes, deliberate omissions, and how
all of it is verified — follows in appendices.

Every rule described here is enforced in the domain and covered by a test.

---

## Q1. What did AI generate, and what did I write or modify myself?

AI tools were used extensively throughout this project. I used Claude as the
primary coding agent to generate and modify a substantial portion of both the .NET
backend and the Angular frontend.

The AI handled much of the initial implementation, including:

- Clean Architecture project structure
- EF Core entities, configurations, repositories and services
- API controllers and validation
- JWT authentication/authorization
- database migrations and seed data
- Angular application structure and UI implementation
- tests and supporting documentation

My role was not limited to accepting generated code. I reviewed the
implementation, made the architectural and product decisions, tested the
application, investigated failures, and directed changes when behaviour did not
match the requirements.

In particular, I reviewed and drove fixes for:

- incorrect distribution data returned by the track list
- track status transition rules
- JWT authorization and security configuration
- CORS configuration
- inconsistent API error responses
- exception information leaking to clients
- database portability
- testing and verification issues
- removal of a domain method that bypassed the track status invariant

The final implementation therefore represents an AI-assisted development process
with human review, testing, debugging, and decision-making rather than code
written entirely by hand.

### How that worked in practice

The working loop was:

```
AI generated a substantial implementation
   → I reviewed it
   → tests and live verification exposed behaviour that did not meet the requirements
   → I identified the root cause
   → I directed the fix and validated it with a regression test
```

The commit history records the shape of that loop rather than a per-file split:

- One import commit — `chore: import the revision project as-is` — establishes
  the starting state.
- Six `fix:` commits follow, each naming a specific defect in that code: the list
  endpoint returning empty distribution arrays, distributing a draft failing
  instead of submitting it, exception messages leaking to callers, a `201
  Location` header pointing at the wrong resource, inconsistent 404 shapes, and a
  track being markable as distributed with nothing actually delivered.
- The rest add capability (`feat:`), tests (`test:`), or restructure
  (`refactor:`) — including removing `MarkAsDistributed()`, an unguarded second
  route into the `Distributed` state.

The verification step is the one that mattered most. The generated code compiled
and returned `200 OK` while producing wrong data, so several defects were only
reachable by asserting on real behaviour rather than by reading the code. Each is
now pinned by a named test:

| Defect | Regression test |
|---|---|
| Track list reported no distributions | `The_list_reports_a_distribution_count_that_matches_the_detail` |
| A draft could not be distributed | `Distributing_a_draft_submits_it` |
| `Distributed` claimable with nothing delivered | `A_submitted_track_with_no_deliveries_cannot_be_marked_distributed` |
| `Distributed` claimable when every delivery was refused | `A_track_whose_only_delivery_was_rejected_cannot_be_marked_distributed` |
| `201 Location` pointed at the collection | `Creating_an_artist_returns_a_location_that_resolves` |
| Paging could repeat or skip rows | `Consecutive_pages_do_not_repeat_rows` |
| Errors were not uniform problem documents | `A_business_rule_failure_returns_problem_json_with_a_trace_id` |
| The role was issued but not enforced | `Login_reports_the_role_so_a_client_can_hide_actions`, plus the `401`/`403` write tests |

The frontend was verified the same way — driven through its states against the
running API, including the `Viewer` 403 path and the empty and error states —
rather than assumed correct because it built.

---

## Q2. What security issues were found (or introduced) in the AI-generated code?

Seven, plus a vulnerable dependency. All were present in the imported code; all
are fixed and tested.

### Hard-coded credentials in the login path

Login compared an email and password against two string literals. There were no
user accounts at all — no table, no hashing, no way to add or revoke anyone.

Accounts now live in a `UserAccounts` table with a unique index on the email.
Passwords are hashed with ASP.NET Core Identity's `PasswordHasher<T>` —
PBKDF2-HMAC-SHA512, 100,000 iterations, per-password salt, constant-time verify.
Hand-rolling any of that is the standard way to get it subtly wrong, so the only
code written is the adapter to the Application-layer interface.

The seeder hashes through that same `IPasswordHasher`, so no code path writes a
plain-text password. That is checkable: the seeded passwords do not appear in the
database file. An integration test asserts the old hard-coded credentials no
longer authenticate.

### The JWT role claim was issued but never enforced

This was the most serious issue. The original code wrote
`ClaimTypes.Role = "Admin"` into every token, then protected endpoints with a bare
`[Authorize]`. The claim was decorative: **any authenticated caller could
distribute a track or change its status.**

Writes now require a named policy:

```csharp
options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
    policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));
```

A `Viewer` role exists specifically so the policy has something to refuse.
`viewer@musicdistribution.local` authenticates successfully and still receives
`403` on every write. A policy that no seeded account can fail is a policy nobody
has tested.

Reads stay anonymous — a catalogue browser has to render before anyone signs in.

### The signing key was in the repository

`appsettings.json` now contains no key. Local runs read one from
`appsettings.Development.json`; every other environment must supply `Jwt:Key` via
user-secrets, the `Jwt__Key` environment variable, or a secret store.

> **On the key that *is* committed.** The JWT signing key in
> `appsettings.Development.json` is a development-only key, included so the
> assessment is runnable immediately after cloning the repository. It is not a
> real credential and is used nowhere outside local development.
>
> Production deployments must provide the signing key through a secret
> manager, environment configuration, or user-secrets, and must not use the
> committed development key. Nothing in the production configuration path depends
> on it: `appsettings.json` carries no key, there is no fallback default in code,
> and the application refuses to start without one being supplied.

There is deliberately **no fallback default**. A committed fallback secret is
equivalent to no signature at all, because anyone with the repository can mint
valid tokens — so the only key in the repository is one explicitly scoped to
Development and documented as such.

`JwtOptionsValidator` runs with `ValidateOnStart()` and fails the boot — not the
first login — when the key is missing or under 256 bits. A key problem that only
surfaces when someone tries to log in is a far worse failure mode than the
application refusing to start.

### The token's own header decided how it was verified

The bearer handler now pins the algorithm:

```csharp
ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
```

Without this, verification is driven by the `alg` header of the token being
verified — a value the attacker supplies.

### Internal exception messages were returned to callers

The exception middleware put `exception.Message` into every response.

Fixing only the `500` branch would have missed most of the exposure.
`InvalidOperationException` mapped to `409` *with its message*, and EF and LINQ
throw that type routinely for their own reasons — so an internal failure reached
the caller as a business-rule violation carrying framework text, which can include
SQL, connection details, or file paths.

The fix is a type that means "the domain said no on purpose":

```csharp
public class DomainException : InvalidOperationException
```

Only `DomainException` surfaces its message. It derives from
`InvalidOperationException` so existing catch sites keep working; anything else
reaching the middleware is treated as a defect, and the caller gets fixed text
plus a `traceId` while the real exception goes to the log at `Error`.

### A failed login distinguished "no such user" from "wrong password"

An unknown email and a wrong password now return the same `401` with the same
body. Distinguishing them turns login into a way to enumerate which addresses have
accounts.

For the same reason `LoginRequestValidator` checks only that a password is
present. A minimum-length rule would reject some passwords before the hash
comparison and leak something about what is on file.

### CORS was not configured at all

Nothing was registered, so a browser client on another port could not call the API.
Origins now come from `Cors:AllowedOrigins` — `http://localhost:4200` (Angular),
plus `5173` and `3000`.

`AllowAnyOrigin` is deliberately avoided: it cannot be combined with credentials,
and it would let any site on the internet drive the API with a signed-in user's
token.

### Other hardening

| Change | Reason |
|---|---|
| `Microsoft.AspNetCore.OpenApi` 10.0.8 → 10.0.11 | 10.0.8 pulled `Microsoft.OpenApi` 2.0.0, carrying GHSA-v5pm-xwqc-g5wc |
| OpenAPI document served only in Development | The document is a complete map of every endpoint and the shapes it accepts |
| Emails normalised to lowercase on write and lookup | Otherwise account matching depends on database collation |
| Token lifetime capped at 24h, default 60 min | There is no revocation story, so a stolen token is usable for exactly this long |

---

## Q3. One thing the AI got wrong that had to be fixed

### The list endpoint silently returned wrong data

`GET /api/tracks` mapped its response from `track.Distributions` without the query
ever eager-loading that navigation property. EF returned an empty collection, the
mapper faithfully projected it, and every track in the list came back as
`distributions: []` — while `GET /api/tracks/{id}` showed the same track with three
DSPs attached.

**Why this is the worst kind of wrong:** nothing failed. No exception, no warning,
no log line, a `200 OK` every time. The code reads correctly — the mapping
expression is *right*, and it is the query feeding it that is incomplete, so the
defect is invisible at the point where the wrong data is produced. A reviewer
reading the mapper finds nothing. The endpoint reported, with full confidence, that
a catalogue of distributed tracks had been sent to nobody.

It is also characteristic of generated code: the detail endpoint's mapping was
correct and the list endpoint mirrors its shape, but a mapping copied between two
endpoints does not carry the `Include` that made it work in the first place. The
two pieces are consistent with each other and wrong together.

The fix is one line in the repository query. The lesson is the reason the
integration suite exists: this class of bug is only visible from outside, by
asserting on a real response body.

### Two more worth recording

**The `Distributed` status could be claimed with nothing delivered.** The original
invariant allowed `Submitted → Distributed` with zero deliveries, or with every
delivery `Rejected`. This is wrong because the status is not an internal flag — it
is a claim about the outside world, asserting the release reached a DSP. A track
sent nowhere, or refused by everyone, recorded as `Distributed` is a database
stating that a release is live when nothing is. The rule is now written in the
positive form so it reads as what it means:

```csharp
var hasValidDistribution = _distributions.Any(
    d => d.Status == DistributionStatus.Pending ||
         d.Status == DistributionStatus.Live);
```

`MarkAsDistributed()` was removed at the same time — it set the status without
checking deliveries, making it an unguarded second door into the same state. A rule
with a bypass beside it is one refactor away from not being a rule.

**A verification script reported PASS without asserting anything.** An ad-hoc check
written to confirm an endpoint's behaviour printed `PASS` without ever comparing the
response's status code to the expected one. It passed against a broken endpoint.
This is worth recording because it is the failure mode that matters most when
working quickly with AI: not code that breaks, but a check that *confirms* while
testing nothing, which is worse than having no check at all — it converts an
untested path into one believed to be tested. The real assertions now live in the
integration suite, where a wrong status code fails the run.

---

# Appendices

## A. Business rules

The rules live on the `Track` aggregate, not in controllers or services. A track's
status and its per-DSP deliveries can only change through methods on the entity, so
there is one place to read them and one place they can be violated.

```
Draft ──────────► Submitted ──────────► Distributed
        submit                 deliver
```

- **Nothing returns to `Draft`.** A status that could be rewound would not mean anything.
- **`Distributed` is terminal.** No transition leaves it.
- **Re-applying the current status is a no-op**, so `PATCH` is idempotent — a retried request after a dropped response does not fail.

**Distributing a draft submits it.** `POST /api/tracks/{id}/distribute` on a `Draft`
track creates the deliveries *and* moves the track to `Submitted`. Sending a track
to a DSP is what submitting it means; requiring a separate `PATCH` first would make
the caller state the same intent twice and leaves a window where a track has
deliveries but claims to be a draft.

**`Distributed` requires something to actually be out there** — see Q3.

```
Submitted ──┬── no deliveries ─────────────────── 409
            ├── every delivery Rejected ───────── 409
            └── ≥1 delivery Pending or Live ───── Distributed
```

**One track reaches a DSP once.** Enforced twice on purpose: in the aggregate, so
the caller gets a `409` explaining the problem, and by a unique index on
`(TrackId, DspId)`, so a race between two requests cannot produce a duplicate the
in-memory check missed.

**Distribution is all-or-nothing.** A request naming three DSPs where one is already
delivered fails entirely. `SaveChangesAsync` runs after the whole loop, so a
rejected request leaves no partial state — verified by a test that counts the
deliveries afterwards.

**Track status and delivery status are separate fields.** A track can be `Submitted`
while its deliveries are independently `Pending`, `Live`, or `Rejected`. Collapsing
them would lose the case that matters most: a release that went to three DSPs, went
live on two, and was refused by the third.

| Data-integrity rule | Where |
|---|---|
| ISRC unique across the catalogue | Unique index, plus a pre-check returning `409` rather than a database error |
| ISRC is 12 characters in the standard form | `CreateTrackRequestValidator` |
| A track must reference a real artist | Checked before insert, `404` if not |
| A delivery must reference a real DSP | Checked before insert, listing the missing ids |

## B. Other correctness fixes

Defects rather than design choices, but each changed observable behaviour.

| Defect | Effect |
|---|---|
| `CreatedAtAction` named an action with no `id` parameter | The `201` `Location` header pointed at the collection, not the new resource |
| Genre filtering compared with `==` | Worked on SQL Server's case-insensitive collation; would have silently returned nothing on SQLite |
| `GetById` returned an ad-hoc `{ message }` object | Two different error shapes for one status code |
| `Response.ContentType` set before `WriteAsJsonAsync` | Problem documents went out labelled `application/json`; the content type has to be passed to the call, since the serialiser overwrites the property |
| List ordering had no tie-breaker | Under a non-deterministic sort, a client paging through could see one row twice and another never |

The last three were found by tests rather than by reading — two by the integration
suite, one by a manual check *after* the suite was green, because the existing test
exercised the write path and the broken one was the read.

## C. Deliberately not implemented

Listed so the gaps read as decisions rather than oversights.

- **No refresh tokens or revocation.** Tokens are short-lived instead. Revocation needs a store and an eviction policy, a larger design than this exercise.
- **No DSP callback endpoint.** A delivery's status can be set in the domain (`MarkLive`, `Reject`) but nothing exposes it over HTTP, because a real integration would authenticate the DSP's callback rather than trust an open endpoint. The integration tests set these directly on the database for that reason.
- **No takedowns.** Removing a live release is a different lifecycle, not a status change, and the current rules deliberately refuse to fake it by reverting to `Draft`.
- **No rate limiting on login.** The right layer for that is the gateway, not the application.
- **SQLite, not SQL Server.** The project is meant to be cloned and run. The original connection string needed a local `SQLEXPRESS` instance and Windows authentication, so it only ran on the machine it was written on.
- **Seeded accounts have published passwords.** They are development fixtures, required to demonstrate the role split. Any real deployment supplies its own `Jwt:Key` and its own accounts; the application refuses to start without the former.

## D. Verification

**90 backend tests · 90 passed · 0 failed · 0 skipped.**

**50 unit tests** on the aggregate's lifecycle rules, `UserAccount` invariants,
`AuthService` against hand-rolled fakes, and the validators.

**40 integration tests** booting the real application through
`WebApplicationFactory` — real middleware, real authentication handler, real
authorization policies — against a throwaway SQLite file per test class. These
cover what unit tests structurally cannot: that an anonymous write is `401` and a
`Viewer` write is `403`, that the old hard-coded credentials no longer
authenticate, that a `Location` header resolves, that a rejected distribute leaves
nothing behind, and that consecutive pages do not repeat rows.

Every defect in Q3 and Appendix B has a regression test.

The frontend is verified by `ng build` and by driving the running application
through its states — track list, status filtering, track detail with per-DSP
statuses, the signed-out, `Viewer` (403) and `Admin` views, client-side validation,
the empty-filter and 404 paths, and a 390px viewport.
