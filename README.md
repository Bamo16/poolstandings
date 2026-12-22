# poolstandings

Follow a prediction pool from your phone: who is winning, who picked what, and live scores while the
games are on. **[See a demo pool](https://poolstandings.vercel.app/demo)**, whose twelve entrants are
invented.

It began as a way for a family to follow its college bowl pool without emailing a spreadsheet around.
No login is needed to follow one, and the site never lists the real ones.

## How it works

- Pages are ASP.NET Core (Blazor, rendered on the server) with one small script. They run in a
  container on Vercel, with Postgres on Neon.
- Results come from ESPN's public scoreboard, fetched when somebody opens a page and the stored copy is
  due. There is no background job.
- Pools share a slate of games, so a second pool on the same games is only an import.

The plan is in [docs/phase-1.md](docs/phase-1.md), the reasons in [docs/adr](docs/adr), and the terms in
[GLOSSARY.md](GLOSSARY.md).

| project | holds |
|---|---|
| `src/PoolSite.Core` | the slate, scoring, tiebreakers and places |
| `src/PoolSite.Data` | the database |
| `src/PoolSite.Web` | the site |
| `src/PoolSite.Cli` | loads slates and imports entries |

## Run it

Needs the .NET 11 SDK and Docker.

```bash
docker compose up -d
dotnet run --project src/PoolSite.Cli -- load-slate slates/2026-27-bowls --name "2026-27 bowls"
dotnet run --project src/PoolSite.Cli -- import demo/entries.csv --slate slates/2026-27-bowls \
    --group demo --group-name "Demo" --pool bowls-2026 --pool-name "2026-27 bowls"
dotnet run --project src/PoolSite.Web    # http://localhost:5210/demo
```

`import` also reads a commissioner's workbook: give it `--sheet` and `--columns`. Importing a pool again
replaces its entries. Both commands work on the development database unless given `--live`, which uses the
`ConnectionStrings:Live` user secret. The site itself reads `ConnectionStrings:PoolSite`.

The tests use Docker for a throwaway Postgres:

```bash
dotnet test --solution poolstandings.slnx
```

## Before committing

This repo is public and holds no real entrant's name, contact details or picks. A hook refuses
spreadsheets, `.env` files and any word in a git-ignored `private-words.txt`, and refuses every commit
while that list is missing:

```bash
git config core.hooksPath .githooks
dotnet tool restore
```
