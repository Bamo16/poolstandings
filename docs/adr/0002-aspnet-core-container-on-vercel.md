# ASP.NET Core in a container on Vercel, with Neon Postgres

The site is C#: ASP.NET Core rendering pages on the server, packaged as a container, on Vercel's free
Hobby plan, with Postgres on Neon's free plan. C# is the maintainer's specialty and a bowl scorer already
exists in it; server-rendered pages are light on phones and keep the rules on the server.

## Considered options

- **React, Supabase and Vercel** (the 2026 Masters app). Proven, but it means rewriting the scorer,
  relying on database access rules for safety, and Supabase pausing free projects after a week idle.
- **Blazor WebAssembly.** An empty app measured 2.8 MB compressed (2026-12-22), before any of our
  code, and it still needs a server to keep entries out of the public repo.
- **A static page** like the 2026 bracket tracker. Quickest, but the picks would sit in the public repo
  and it would be thrown away once the site takes entries.

## Consequences

- Vercel's container runtime is in beta, so proving a deploy came first in the build. The fallback is
  the same container on Azure Container Apps, which has a free monthly allowance but can bill past it.
- Hobby never bills, but a team that exceeds its allowance is paused, with every site on the account,
  until someone acts on it.
- An idle instance shuts down after 5 minutes. Public pages are therefore cached by the CDN and served
  stale while they refresh, so most visitors never wait for a cold start.
- Measured on 2026-12-22: 2.6 seconds for the first page after ten idle minutes, with the container and
  Neon both asleep; about 0.2 seconds and 10 to 40 ms of CPU for an uncached page after that. A few
  connections to Vercel dropped or hung before reaching the container, and an unrelated site on Vercel
  did the same.
