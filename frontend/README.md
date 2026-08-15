# Music Distribution — front-end

An Angular 20 client for the Music Distribution API, styled to a supplied
**Obsidian Slate** design system — a dark, developer-tool aesthetic with a violet
accent, whose tokens live in `src/styles.css`.

Standalone components, signals throughout, no state-management library and no UI
framework — the design system is ~500 lines of CSS custom properties in
`src/styles.css`.

---

## Keep this repository out of any path containing `#`

It previously lived under `D:\C#\revision\…`, where the dev server could not start
at all. `#` is the URL fragment delimiter, and Angular's dev server is Vite-based;
Vite addresses some modules by absolute path:

```
http://localhost:4200/@id/D:/C#/revision/…/node_modules/vite/dist/client/env.mjs
                              ↑ the URL ends here
```

The browser drops everything from the `#`, the server answers the truncated path
with `index.html`, and the module is rejected for having a MIME type of
`text/html`. Nothing loads and the page stays blank.

No configuration avoids it. Disabling Vite's dependency pre-bundling
(`"prebundle": false`) fixes the `/@fs/` half, but the Vite client script is
injected regardless of `hmr` and `liveReload` and breaks in the same way. A
directory junction does not help either — Vite resolves symlinks with `realpath`
and lands back on the original path.

Worth knowing because it is easy to misdiagnose: `ng build` is **not** affected. It
never serves over HTTP, so it compiles cleanly even from a `#` path. Only
`ng serve` breaks.

---

## Running it

Two terminals.

**API** — from the repository root:

```bash
dotnet run --project MusicDistribution.API --launch-profile http
```

That serves `http://localhost:5176` and seeds a SQLite database on first run.

**Front-end** — from `frontend/`:

```bash
npm install
npm start
```

Then open `http://localhost:4200`.

### Why there is a proxy

`proxy.conf.json` forwards `/api` to `http://localhost:5176`, so the browser only
ever talks to one origin and CORS never engages.

This matters: the API's allow-list (`Cors:AllowedOrigins` in `appsettings.json`)
names ports 5173 and 3000. Angular's dev server runs on 4200. Calling the API
directly would need that list edited — the proxy means the backend needs no change
at all to run this client.

### Signing in

Browsing is anonymous. The seeded accounts are on the sign-in form:

| Account | Password | Can do |
| --- | --- | --- |
| `admin@musicdistribution.local` | `Admin#2026` | Create tracks, distribute, change status |
| `viewer@musicdistribution.local` | `Viewer#2026` | Read only — every write is refused with 403 |

The Viewer exists to demonstrate that `RequireAdmin` is actually enforced. The UI
hides admin controls from a Viewer *and* renders the 403 if one is ever reached, on
the principle that `LoginResponse.Role` is a UI convenience and the API is the
security boundary.

---

## Where things are

```
src/app/
  core/          API types, HTTP client, auth store, interceptor, error parsing
  shared/        Icon, status badge, artwork, DSP mark, dialog, notices
  layout/        The shell: sidebar rail + routed content
  features/
    tracks/      List, detail, add-track dialog
    artists/     Roster
    dsps/        Delivery targets
```

Filters on the track list live in the query string (`?status=&genre=&artistId=&page=`),
so a filtered view can be linked, bookmarked and reached again with the back button.

---

## Departures from the reference design

The design was drawn before it met this API. Four things in it have no backing data,
and each was changed rather than faked.

**Search box → artist filter.** The mock has "Search track or artist". `GET /api/tracks`
accepts `artistId`, `genre` and `status`; there is no search parameter. A box that
filtered only the 20 rows already on screen would look like search and behave like
nothing of the kind.

**"3/3 Live" in the list → a DSP count.** `TrackListItemResponse` carries
`distributionCount` and no live count — deliberately, per its XML docs, so listing
200 tracks does not drag every delivery row along. The list says how many DSPs a
track reached; the detail page, which has the delivery rows, gives the verdicts.

**Album artwork → generated gradients.** There is no artwork in the domain. Rather
than point at a placeholder service, each track's cover is a gradient seeded from
its ISRC, so the same track always renders the same square and the app looks
finished with no network.

**Audio file card and "Edit metadata" → removed.** The domain has no audio file, and
the API exposes no metadata update — only `PATCH /status` and `POST /distribute`.
The rejected-delivery card in the mock shows an error message and a "Fix issue"
link; `TrackDistributionResponse` has no reason field, so the badge says `Rejected`
and stops there rather than inventing a cause.

## Lifecycle rules are mirrored, not guessed

`Track.UpdateStatus` refuses several transitions. The detail page only offers the
ones that will succeed:

- Draft may only become Submitted — it cannot jump to Distributed.
- Submitted may become Distributed only with at least one Pending or Live delivery.
- Distributed is terminal.

When no transition is available the page says why. The server stays the authority —
a `DomainException` comes back as a 409 and is rendered — but the user should not
have to learn a business rule by tripping over an error.
