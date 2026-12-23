# Phase 1: the 2026-27 bowl tracker

A website where entrants see the standings and who picked what, updated from ESPN. Live before the
first game on **Sat 2026-12-26, 11:00 am Central**. Reasons are in `adr/`, terms in `../GLOSSARY.md`.

Not in phase 1: logins, corrections, taking entries, notifications, what could still happen.

## Shape

One .NET 11 solution, named `poolstandings` like the GitHub repo and the Vercel project:

- `PoolSite.Core`: slate, scoring, tiebreakers, places. No database or web code.
- `PoolSite.Data`: the database, shared by the site and the CLI.
- `PoolSite.Web`: Blazor pages rendered on the server, with no interactive mode and one small script.
- `PoolSite.Cli`: loads a slate and imports entries, the demo's included. Run locally.
- Tests for Core, Web (with the database) and Cli. EF Core with Npgsql; Neon in production, Postgres in Docker for development.

## Data

| table | holds |
|---|---|
| `group` | slug, name, current pool |
| `pool` | group, slug, name, slate, format (`pick-winners`), paid places, ordered list of tiebreakers |
| `pool_game` | pool, game number, points |
| `entry` | pool, display name (first name; add an initial if two match), slug |
| `pick` | entry, game number, team |
| `slate` | slug, name, when ESPN last answered |
| `game` | slate, number, round, name, two sides (a team, or the winner of an earlier game), ESPN event id, kickoff |
| `team` | slate, id, name, short name, ESPN team id, seed |
| `result` | slate, game number, winner (empty if cancelled), both scores, time stored |

The slate is ready in `../slates/2026-27-bowls/`, checked against ESPN on 2026-12-22. `points` there
are the pool's; `workbook` is the short team name the commissioner's workbook uses, for the import.

## Scoring

- A right pick earns the game's points. A later playoff pick is right when that team wins that game,
  whoever it beat. A game that isn't over, or was cancelled, counts neither way.
- Tiebreakers in order: champion right; semi-finals right; quarter-finals right; round-1 games right;
  all games right; then points in game 35, 34, and so on. The first five apply all season, as in the
  commissioner's workbook. The last applies only once every game has a result.
- Entries still level share a place, and the next place skips past them (1st, 2nd, 2nd, 4th).

## Results

`https://site.api.espn.com/apis/site/v2/sports/football/college-football/scoreboard?seasontype=3&week=1&limit=200`
returns every game (67 KB compressed). Match on the event id.

- Rendering a page fetches it if the last fetch is over 30 seconds old and a game has kicked off without
  a stored result, or if kickoff times are over 6 hours old. There is no background job.
- Store a result when the game is completed and has a winner, or is cancelled. Insert only; never
  replace. A postponed game stays unplayed. Scores of games in progress are kept in memory only.
- Allow 3 seconds. If ESPN fails, show what is stored, with the time it was last updated.

## Pages

Designed for phones first. The look follows the maintainer's 2026 bracket tracker (condensed headings, a
score ticker, team logos, tabs), as a reference and not a copy. Logos come from ESPN's image server. `/family` is the group's current pool; every pool also has its own address,
`/family/bowls-2026`, where the pages below live.

1. **Standings**, which open first: place, name, points, points behind the leader, right and wrong, and
   champion pick, marked once that team is out. The paid places are highlighted, without amounts. A
   shared place reads `T2`.
2. **An entry**: its place, points, points behind, potential points, right and wrong, then all 35 picks
   marked right, wrong or still to play, with points. A pick whose team is
   already out counts as wrong straight away in how it looks, not in the right-and-wrong count.
3. **Games**: live with scores, then upcoming, then finished. Opening one shows who picked each side;
   from the quarter-finals on, that includes picks for teams that didn't get there.
4. **My picks**: a tab on every page. It opens your entry, or, until you have said which one is you, a list
   of the names to choose from (`/family/bowls-2026/me`). Standings and Games point to that list until then.
5. **Home** (`/`): what the site is, and a link to `/demo`. It never lists the real groups.

- **"This is me"**: choosing your name, or tapping this on an entry, highlights that entry everywhere on that phone, and
  every game then says which team you picked without being opened. Kept in the
  browser, so pages stay the same for everyone.
- **Times** show in the viewer's time zone, and in Central if the script doesn't run.
- **Staying current**: pages send `Cache-Control: public, max-age=0, s-maxage=30, stale-while-revalidate=86400`
  and never a cookie, which would stop them being cached. Vercel keeps `s-maxage` and what follows it to
  itself, so `max-age=0` is there to tell the browser to ask again. The script reloads the content every minute
  while the page is visible, and at once if the page it got is over a minute old.
- Pool pages other than the demo send `X-Robots-Tag: noindex`.

## Build order

1. **Safety, before the first commit.** A pre-commit hook in `.githooks/` that refuses spreadsheets,
   PDFs, saved emails, `.env` files and whole words listed in the git-ignored `private-words.txt`, and refuses to run if
   that list is missing. Prove it refuses each. Then `git init`, commit, and create the public repo.
2. **Prove the hosting.** Deploy a page that reads one row from Neon. Measure the first load after ten
   idle minutes and the CPU time per page. If the cold load is over 5 seconds or the deploy won't work,
   move the same container to Azure Container Apps, and tell the maintainer first, because it can bill.
3. **Core**, ported from the existing scorer, with its tests.
4. **Import**, then results, then pages.
5. **Demo**: 12 invented entrants on the same slate, created by the CLI from a file in the repo.
6. **README** with a link to the demo.

## Done when

- All 630 picks match both the workbook and the PDF that was sent to every entrant.
- Standings match a separate calculation from the same results, for the real pool and for made-up
  seasons covering ties at every tiebreaker, a cancelled game, and a finished season.
- A second pool on the same slate works with an import and no new code.
- With ESPN unreachable, pages still load and show when they were last updated.
- No page of one group mentions another, and none sets a cookie.
- The maintainer has opened it on a phone and is happy. The real link then goes to the commissioner,
  who emails it to the entrants.

## After phase 1

1. **The office pool**: an import, once the commissioner supplies the finished sheet.
2. **What could still happen**: try winners for the remaining games; who can still finish first or in a
   paid place, checking every combination once 16 or fewer games are left (from Dec 30); and all 8
   outcomes with the full finishing order once only the semi-finals and final remain (after Jan 2). No
   win percentages: the combinations are not equally likely.
3. **Taking entries**, when the next pool wants it. This brings logins, a deadline enforced on the
   server, and saving an entry with all its picks in one step (the 2026 Masters app saved them
   separately, so a failure could leave an entry with no picks).
4. **Perhaps one day, open to anyone**: people set up their own pools and rules, with sign-up and
   payment. Groups leave room for it and nothing else is built towards it. Handling other people's entry
   fees and payouts needs legal advice first, and free hosting plans may not allow it.
