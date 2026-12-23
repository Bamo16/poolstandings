# UX pass 01: who picked whom

Input: the maintainer's feedback on the first version of the games page. Sources fetched 2026-12-22.

## Complaints answered

| what was hit | answered by |
|---|---|
| "Who picked whom" repeats on every game | 1 (a caret on the card), 2 (the words appear once, at the top) |
| The opened list doesn't look like the rest of the page | 3 (names as text, not chips) |

## Controls

| # | control | task | pattern | reuse |
|---|---|---|---|---|
| 1 | Opening a game | show and hide | disclosure, as an expandable tile | the card's `<details>` |
| 2 | Opening every game | an action | "expand all" button | `.button` styles |
| 3 | The names | read-only evidence | labelled text list | the page's small headings |

## 1. Opening a game

**Task.** See who picked each team in one game. **Pattern:** disclosure
([APG](https://www.w3.org/WAI/ARIA/apg/patterns/disclosure/)), drawn as an expandable tile
([Carbon](https://carbondesignsystem.com/components/tile/usage/)).

**Fit.** GOV.UK uses [details](https://design-system.service.gov.uk/components/details/) for "information
that only some users will need" and warns against hiding what most need. The counts, which everyone needs,
stay visible; the names matter for the few games somebody cares about at the moment. The signal is a caret:
[NN/g](https://www.nngroup.com/articles/accordion-icons/) found it "most clearly indicated to users that it
would open an accordion in place", and an arrow or plus no better than nothing.

**Candidates.**
- *Names always shown* lost because the same names would repeat on 35 cards and bury the schedule, and a
  bigger pool would make it worse.
- *A disclosure per team* lost because comparing the two sides would take two taps.
- *A dialog or a page per game* lost because it leaves the list, and two games can't be open together.
- *A tooltip on the count* lost because phones have no hover.

**Built in / ours.** `<details>` gives the keyboard, focus and open state with no script. Ours: the caret, a
hover state, and keeping games open when the page refreshes.

**Must set.** The whole closed part of the card opens it, as Carbon does for a tile with nothing else to
click. A second click closes it. Any number can be open. Closed at rest.

**Cost.** None: the names are already in the page.

**Places.** Games page only. A "what could still happen" page would reuse the card.

## 2. Opening every game

**Task.** Compare games without opening each one. **Pattern:** "Expand All"
([NN/g](https://www.nngroup.com/articles/accordions-on-desktop/)), beside one sentence that says what
opening a game shows.

**Candidates.** *A setting that is remembered* lost because the page would stay long on the next visit.

**Must set.** Reads "Show all picks", or "Hide all picks" once every game is open, however they were opened.
Hidden when the script doesn't run; the sentence stays.

## 3. The names

**Task.** Read who is on each side and find yourself. **Pattern:** plain text under a small heading.

**Fit.** The chips were wrong here. Carbon keeps a border for tags that can be selected or used, "to indicate
at a glance that these variants have increased interactivity"
([tag](https://carbondesignsystem.com/components/tag/usage/)); these names do nothing.

**Must set.** Team heading with its logo; "Nobody" when empty; "already out" or "didn't get here" for a team
that isn't in the game; your own name in the accent colour and heavier.

## 4. Your own pick

Added after the commissioner's first look: "who did I pick" is the first question once you see a score.
The count beside your team reads "You + 14" (or "Only you") on the closed card, and a line says who you picked
when that team isn't in the game. It uses "This is me".

That button alone was not found: it sat on an entry's page, and the My picks tab stayed hidden until it was
used. The tab now always shows, and opens a list of names until you have chosen one. The names are links, so
the list works without the script. A drop-down lost because the arrow keys commit a choice in one while you
are still moving through it.

## Decisions for the maintainer

None changed: opening a game still shows who picked each side, as `../../phase-1.md` says.
