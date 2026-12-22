# The repo is public and holds no people

The code is public so it can be shown; everything about real people stays out of it. Entries live only
in the database, secrets only in the host's settings, and the workbook is read from a path outside the
repo by a tool that runs on the maintainer's machine. Docs say "the commissioner", never a name; tests
and the demo pool use invented entrants. Because git keeps everything ever committed, this is enforced
before a commit: a hook refuses spreadsheets, `.env` files and any word on a git-ignored list of
private words.
