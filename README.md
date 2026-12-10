# Lattice

Match analysis from real football event data: pass networks, shot maps and player numbers, built from
[StatsBomb open data](https://github.com/statsbomb/open-data) (loaded and tested with FA WSL 2020/21).

![Lattice showing Manchester City 2–2 Chelsea: pass network, shot map and player table](docs/screenshots/01-match-overview.png)

## Reviewing a match

The screenshots follow one real match, **Manchester City 2–2 Chelsea** in the Women's Super League
(21 April 2021), from loading the data to reading the numbers. They were taken from a local run.

### 1. Load a season from the command line

The pipeline lists what StatsBomb has published, then loads a season into PostgreSQL. As it loads each match, it
checks that the goals it counted from the event data add up to the official score.

![The pipeline listing competitions and loading matches, ending "All 12 matches reconcile with the official score"](docs/screenshots/07-pipeline-cli.png)

### 2. See how each team moved the ball

Pick a match and a team. Each player sits at their average position when passing or receiving. Thicker lines mean
more completed passes between that pair, and the slider hides links below a minimum. Both teams' strongest links
start with the keeper and centre-backs (Roebuck, Greenwood, Dahlkemper for City; Berger, Ingle, Bright for Chelsea).
City keep linking up further forward, through Walsh, Stokes and Weir. Chelsea have hardly any 8+ links past halfway.
Positions are averaged over the whole match, so substitutes can sit on top of the players they replaced. Cutting
the network at the first substitution is on the list below.

<table>
  <tr>
    <td><img src="docs/screenshots/02-pass-network-city.png" alt="Manchester City pass network" width="420"></td>
    <td><img src="docs/screenshots/03-pass-network-chelsea.png" alt="Chelsea pass network" width="420"></td>
  </tr>
  <tr>
    <td align="center">Manchester City, links of 8+ passes</td>
    <td align="center">Chelsea, same match and threshold</td>
  </tr>
</table>

### 3. See where the shots came from

Both teams on one pitch: City attack right, Chelsea left. Circle size is the chance's xG, and filled circles are goals.

![Shot map for both teams](docs/screenshots/04-shot-map.png)

### 4. See who did what

The player table sorts by xG, with completed passes, pass accuracy and progressive passes alongside.

![Player table for Manchester City](docs/screenshots/05-player-table.png)

### 5. Share it, or use it on a phone

The address bar always holds the current view (`#/match/3775576?team=746&min=8`), so a link opens exactly the same
picture. The layout stacks into one column on a phone.

<img src="docs/screenshots/06-mobile.png" alt="Lattice on a phone" width="260">

## How it's built

```
StatsBomb JSON ──► [Python] pipeline ──► PostgreSQL ◄── [C#] ASP.NET Core API ◄── [React] pitch views
                   parse, metrics,                      read-only, EF Core,        pass network,
                   self-check                           validation, paging,        shot map, table
                                                        caching, rate limits
```

## Why it is split this way

| Part | Language | Why |
|---|---|---|
| `pipeline/` | Python | Batch data work: parse, compute, load. Short, readable, easy to test. |
| `api/` | C# / .NET 10 | Long-running service: typed contracts, input validation, proper HTTP errors. |
| `web/` | TypeScript / React | Draws the pitch as SVG in StatsBomb's own 120×80 units, so data needs no conversion. |
| `db/schema.sql` | SQL | **One** source of truth for table shapes. Python writes, C# only reads, so there are no EF migrations. |

## Run it

Needs Docker, Python 3.11+, Node 22 and (for local C# work) the .NET 10 SDK.

```bash
docker compose up -d db                       # PostgreSQL, schema applied on first start

cd pipeline
python -m venv .venv && .venv/Scripts/activate   # (macOS/Linux: source .venv/bin/activate)
pip install -e ".[dev]"
python -m lattice_pipeline competitions        # what's available
python -m lattice_pipeline load --competition 37 --season 90   # WSL 2020/21, 131 matches
cd ..

docker compose up -d --build api              # API on http://localhost:5080  (or: dotnet run --project api/Lattice.Api)

cd web && npm install && npm run dev          # UI on http://localhost:5173
```

## API

| Endpoint | |
|---|---|
| `GET /api/competitions` | Loaded competitions and seasons |
| `GET /api/matches?competitionId=&seasonId=&teamId=&page=&pageSize=` | Paged match list, newest first |
| `GET /api/matches/{id}` | One match |
| `GET /api/matches/{id}/players` | Per-player passes, pass %, progressive passes, shots, goals, xG |
| `GET /api/matches/{id}/shots` | Every shot with pitch coordinates, for the shot map |
| `GET /api/matches/{id}/pass-network?teamId=&minPasses=3` | Nodes (average positions) and links (completed passes between pairs) |
| `GET /api/players/{id}/season-stats?competitionId=&seasonId=` | Season totals, including goals minus xG |
| `GET /openapi/v1.json`, `GET /health` | OpenAPI document, health check |

Bad input returns `400` with RFC 7807 problem details; unknown ids return `404`. More than 120 requests a minute
from one client returns `429` with `Retry-After`, in the same problem-details shape.

## How I checked it works

18 focused tests in total. Each one checks a rule that would be easy to get wrong.

- **Python, 7 tests (pytest).** Tiny hand-made inputs where the answer is obvious. For example, a pass from 60 m to
  45 m from goal is exactly 25% closer, so it counts as progressive; a pass to 45.1 m doesn't.
- **Reconciling against real results.** Every loaded match is checked: goals counted from events must equal the
  official score. The pipeline exits non-zero if not, and CI runs it on real data.
- **C#, 9 tests (xUnit).** The pass network rules, plus integration tests that start the real API in memory
  (`WebApplicationFactory`) against a seeded database: listing and paging, 400s for bad input, 404s, season totals,
  a repeated read coming from the cache, and the 429 once a client passes its limit.
- **React, 2 tests (Vitest).** Pitch maths: mirroring away shots, node scaling, name shortening.
- **Manual end-to-end check** against PostgreSQL. Example: Man City 4–0 Birmingham returns 27 shots and 4 goals.

![All 18 tests passing: 7 pytest, 9 xUnit, 2 Vitest](docs/screenshots/08-tests.png)
- **CI** (`.github/workflows/ci.yml`) runs all of the above on every push, plus a job that loads real matches
  into a Postgres service container and queries the API, including season totals (so the SQL `GROUP BY` really
  runs on PostgreSQL) and a second identical request that must come back from the cache.

### A bug the self-check caught

The first full load reported two matches where the home side's goals were one short of the official score.
In both, the missing goal was an **own goal**. StatsBomb records those as `Own Goal For` / `Own Goal Against`
events, not shots. They now count towards the team's score but not towards any player's goals. There's a regression
test for it (`test_score_check_catches_a_missing_own_goal`), and all 131 matches of the 2020/21 season reconcile.

## Decisions and definitions

- **Progressive pass:** completed, starts outside the passer's own defensive 40% (x ≥ 48), and ends at least
  25% closer to the centre of the goal. Providers define this differently; this definition is ours and is tested.
- **Pass network positions:** the average of where a player passed from and received passes, across the whole match.
  A stricter version would stop at the first substitution, which is a sensible next step.
- **Loading is idempotent:** each match is replaced inside one transaction, so re-running is safe and a crash never
  leaves half a match.
- **Read-only API:** EF Core with change tracking switched off, and DTOs kept separate from the database entities.
- **Cached responses:** match data never changes once loaded, so every `/api` response is kept in ASP.NET Core's
  output cache for ten minutes, keyed by path and query string. A pass network for a popular match is worked out
  once, not once per viewer. Everything cached carries one tag, so a reload can clear it all in one call.
- **Totals summed in the database:** season stats are one `GROUP BY` query returning a single row, not every match
  row fetched and added up in C#.
- **Rate limiting:** ASP.NET Core's built-in limiter, a fixed window of 120 requests a minute per client address,
  configurable under `RateLimiting:PermitPerMinute`. Health checks are exempt, since they come from the platform.
  The counters live in the process, which is right for one instance; several instances would each allow the full
  rate, and a shared store such as Redis would be the fix.

## What I'd do next

- Pass networks up to the first substitution only, plus a time-range filter.
- Integration tests against real PostgreSQL with Testcontainers, since the in-memory provider can hide SQL translation
  issues. CI's end-to-end job covers the queries that matter most today.
- Pass completion by pitch zone, and xG timelines.
- Pin NuGet versions exactly; they currently float within `10.0.*`.

Data: StatsBomb Open Data, used under their [user agreement](https://github.com/statsbomb/open-data/blob/master/LICENSE.pdf).
