# Results come from ESPN alone

A result is stored the first time ESPN marks the game over, and never replaced. Nobody confirms it and
there is no page for changing it, so phase 1 has no logins at all. We considered a corrections page for
the commissioner and dropped it: the likely cases are a cancelled game, which ESPN reports, and ESPN's
feed breaking, which a page would not fix.

Because a stored result is never replaced, a wrong one can be fixed by editing its row in the database
and will stay fixed. A cancelled game is stored with no winner and earns nobody points.
