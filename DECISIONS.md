# Decisions

Answers to the three Task 3 questions, followed by short appendices on the
business rules and what is deliberately out of scope. Every rule described here is
enforced in the domain and covered by a test.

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

```
AI generated a substantial implementation
   → I reviewed it
   → tests and live verification exposed behaviour that did not meet the requirements
   → I identified the root cause
   → I directed the fix and validated it with a regression test
```

The commit history records that loop: an import commit establishes the starting
state, six `fix:` commits each name a specific defect in it, and the rest add
capability, tests, or restructure.

The verification step mattered most — the generated code compiled and returned
`200 OK` while producing wrong data, so several defects were only reachable by
asserting on real behaviour. Each is pinned by a named test:

| Defect | Regression test |
|---|---|
| Track list reported no distributions | `The_list_reports_a_distribution_count_that_matches_the_detail` |
| A draft could not be distributed | `Distributing_a_draft_submits_it` |
| `Distributed` claimable with nothing delivered | `A_submitted_track_with_no_deliveries_cannot_be_marked_distributed` |
| `Distributed` claimable when every delivery was refused | `A_track_whose_only_delivery_was_rejected_cannot_be_marked_distributed` |
| `201 Location` pointed at the collection | `Creating_an_artist_returns_a_location_that_resolves` |
| Paging could repeat or skip rows | `Consecutive_pages_do_not_repeat_rows` |
| The role was issued but not enforced | `Login_reports_the_role_so_a_client_can_hide_actions`, plus the `401`/`403` write tests |

The frontend was verified the same way: driven through its states against the
running API — including the `Viewer` 403 path and the empty and error states —
rather than assumed correct because it built.

---

## Q2. What security issues were found (or introduced) in the AI-generated code?

Seven, plus a vulnerable dependency. All were present in the generated code; all
are fixed and tested.

**1. Hard-coded credentials in the login path.** Login compared against two string
literals — no accounts, no hashing, no way to revoke anyone. Accounts now live in a
`UserAccounts` table with a unique email index, hashed with ASP.NET Core Identity's
`PasswordHasher<T>` (PBKDF2-HMAC-SHA512, 100,000 iterations, per-password salt,
constant-time verify). The seeder hashes through the same interface, so no path
writes a plain-text password; a test asserts the old credentials no longer work.

**2. The JWT role claim was issued but never enforced.** The most serious issue.
Every token carried `ClaimTypes.Role = "Admin"` and endpoints used a bare
`[Authorize]` — so **any authenticated caller could distribute a track or change
its status.** Writes now require a named policy:

```csharp
options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
    policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));
```

A `Viewer` role exists so the policy has something to refuse: it authenticates and
still receives `403` on every write. A policy no seeded account can fail is a
policy nobody has tested. Reads stay anonymous.

**3. The signing key was in the repository.** `appsettings.json` now contains no
key; other environments must supply `Jwt:Key` via user-secrets, `Jwt__Key`, or a
secret store. `JwtOptionsValidator` fails the boot — not the first login — if the
key is missing or under 256 bits. There is deliberately no fallback default: a
committed fallback secret is equivalent to no signature at all.

> **On the key that *is* committed.** The key in `appsettings.Development.json` is
> a development-only value, included so the assessment runs immediately after
> cloning. It is not a real credential and is used nowhere outside local
> development. Production must supply the key through a secret manager,
> environment configuration, or user-secrets, and must not use the committed
> development key. Nothing in the production path depends on it.

**4. The token's own header decided how it was verified.** The bearer handler now
pins `ValidAlgorithms = [SecurityAlgorithms.HmacSha256]`. Without it, verification
is driven by the `alg` header of the token being verified — attacker-supplied.

**5. Internal exception messages were returned to callers.** Fixing only the `500`
branch would have missed most of it: `InvalidOperationException` mapped to `409`
*with its message*, and EF and LINQ throw that type routinely, so internal failures
reached callers as business-rule violations carrying framework text — potentially
SQL, connection details, or paths. The fix is a type meaning "the domain said no on
purpose", `DomainException : InvalidOperationException`; only that surfaces its
message, and anything else returns fixed text plus a `traceId`.

**6. A failed login distinguished "no such user" from "wrong password".** Both now
return an identical `401` — otherwise login becomes a way to enumerate accounts.
For the same reason the validator only checks a password is present; a length rule
would reject some passwords before the hash comparison and leak what is on file.

**7. CORS was not configured at all.** Origins now come from `Cors:AllowedOrigins`
(`4200`, `5173`, `3000`). `AllowAnyOrigin` is avoided: it cannot be combined with
credentials and would let any site drive the API with a signed-in user's token.

| Other hardening | Reason |
|---|---|
| `Microsoft.AspNetCore.OpenApi` 10.0.8 → 10.0.11 | 10.0.8 pulled `Microsoft.OpenApi` 2.0.0, carrying GHSA-v5pm-xwqc-g5wc |
| OpenAPI served only in Development | The document maps every endpoint and the shapes it accepts |
| Emails normalised to lowercase | Otherwise account matching depends on database collation |
| Token lifetime capped at 24h, default 60 min | No revocation story, so a stolen token is usable for exactly this long |

---

## Q3. One thing the AI got wrong that had to be fixed

### The list endpoint silently returned wrong data

`GET /api/tracks` mapped its response from `track.Distributions` without the query
ever eager-loading that navigation property. EF returned an empty collection, the
mapper faithfully projected it, and every track came back as `distributions: []` —
while `GET /api/tracks/{id}` showed the same track with three DSPs attached.

**Why this is the worst kind of wrong:** nothing failed. No exception, no warning,
a `200 OK` every time. The mapping expression is *correct*; it is the query feeding
it that is incomplete, so the defect is invisible at the point the wrong data is
produced — a reviewer reading the mapper finds nothing. The endpoint reported, with
full confidence, that a catalogue of distributed tracks had been sent to nobody.

It is also characteristic of generated code: the detail endpoint's mapping was
right and the list mirrors its shape, but a mapping copied between endpoints does
not carry the `Include` that made it work — the two are consistent with each other
and wrong together. The fix is one line in the repository query, and it is why the
integration suite exists: this class of bug is only visible from outside, by
asserting on a real response body.

### Two more worth recording

**`Distributed` could be claimed with nothing delivered.** The original invariant
allowed `Submitted → Distributed` with zero deliveries, or with every delivery
`Rejected`. Wrong because the status is not an internal flag — it is a claim about
the outside world, so a track sent nowhere or refused by everyone would be a
database stating a release is live when nothing is. `MarkAsDistributed()` went at
the same time: it set the status without checking deliveries, an unguarded second
door into the same state.

**A verification script reported PASS without asserting anything.** It printed
`PASS` without comparing the response's status code to the expected one, so it
passed against a broken endpoint. This is the failure mode that matters most when
working quickly with AI: not code that breaks, but a check that *confirms* while
testing nothing — worse than no check, because it converts an untested path into
one believed to be tested.

---

# Appendices

## A. Business rules

Rules live on the `Track` aggregate, not in controllers or services.

```
Draft ──submit──▶ Submitted ──deliver──▶ Distributed
```

- **Nothing returns to `Draft`**, and **`Distributed` is terminal** — a status that could be rewound would not mean anything. Re-applying the current status is a no-op, so `PATCH` is idempotent.
- **Distributing a draft submits it.** Sending a track to a DSP is what submitting means; a separate `PATCH` first would make the caller state the same intent twice.
- **`Distributed` requires ≥1 `Pending` or `Live` delivery** (see Q3).
- **One track reaches a DSP once** — enforced in the aggregate (`409`) *and* by a unique index on `(TrackId, DspId)`, so a race cannot produce a duplicate the in-memory check missed.
- **Distribution is all-or-nothing.** `SaveChangesAsync` runs after the whole loop, so a rejected request leaves no partial state.
- **Track status and delivery status are separate fields**, so the case that matters most survives: sent to three DSPs, live on two, refused by the third.

ISRC is unique (index plus a pre-check returning `409`) and validated as 12
characters; tracks and deliveries are checked against real artists and DSPs before
insert.

## B. Other correctness fixes

| Defect | Effect |
|---|---|
| `CreatedAtAction` named an action with no `id` parameter | `201 Location` pointed at the collection |
| Genre filtering compared with `==` | Worked on SQL Server's case-insensitive collation; silently returned nothing on SQLite |
| `GetById` returned an ad-hoc `{ message }` | Two error shapes for one status code |
| `Response.ContentType` set before `WriteAsJsonAsync` | Problem documents labelled `application/json`; the content type must be passed to the call |
| List ordering had no tie-breaker | A client paging through could see one row twice and another never |

## C. Deliberately not implemented

- **No refresh tokens or revocation.** Tokens are short-lived instead.
- **No DSP callback endpoint.** A real integration would authenticate the DSP's callback rather than trust an open one, so `MarkLive`/`Reject` exist in the domain but are not exposed over HTTP.
- **No takedowns.** Removing a live release is a different lifecycle, not a status change.
- **No rate limiting on login** — that belongs at the gateway.
- **SQLite, not SQL Server.** The original connection string needed a local `SQLEXPRESS` instance and Windows auth, so it only ran on the machine it was written on.
- **Seeded accounts have published passwords** — development fixtures, required to demonstrate the role split.

## D. Verification

**90 backend tests · 90 passed · 0 failed · 0 skipped** — 50 unit, 40 integration
(breakdown in the [README](README.md#testing)).

The integration tests boot the real application through `WebApplicationFactory`,
which is what makes them worth having: they cover what unit tests structurally
cannot — an anonymous write is `401`, a `Viewer` write is `403`, the old hard-coded
credentials no longer authenticate, and a wrong response body fails the run. Every
defect in Q3 and Appendix B has a regression test.
