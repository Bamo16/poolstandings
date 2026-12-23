# poolstandings

A website that tracks prediction pools. Read `docs/phase-1.md` (what to build, in order), then
`GLOSSARY.md` (use its terms) and `docs/adr/` (why). `CLAUDE.local.md`, if present, has the private
paths and names.

- **This repo is public.** No real entrant's name, email, phone number or picks in any tracked file,
  commit message or issue. Say "the commissioner" and "the maintainer". Tests use invented people.
- C# formatted with CSharpier, always. It skips `.razor` files, so after editing the C# in one, run
  `uv run --no-project scripts/format-razor.py`. LF line endings.
- Record a decision when it is made: a term in `GLOSSARY.md`, a hard-to-reverse choice as an ADR, a
  change to what is being built in `docs/phase-1.md`.
