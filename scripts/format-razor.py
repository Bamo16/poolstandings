"""Runs the C# in each .razor file through CSharpier, which skips that file type itself.

uv run --no-project scripts/format-razor.py
"""

import pathlib
import re
import subprocess
import sys

repo = pathlib.Path(__file__).resolve().parent.parent
failed = False
for f in sorted((repo / "src/PoolSite.Web/Components").rglob("*.razor")):
    text = f.read_text(encoding="utf-8")
    m = re.search(r"^@code \{\n(.*)^\}\n?\Z", text, re.DOTALL | re.MULTILINE)
    if not m or text.count("@code") != 1:
        if "@code" in text:
            print(
                "FAILED",
                f.name,
                "needs one @code block, last in the file, with its braces unindented",
            )
            failed = True
        continue
    # Markup inside C# isn't C#, so a name of the same length stands in for it.
    held = []

    def hold(markup, held=held):
        held.append(markup.group(0))
        return f"MARKUP{len(held) - 1}".ljust(len(markup.group(0)), "_")

    body = re.sub(r"@<text>.*?</text>(?=[,;]\n)", hold, m.group(1))
    done = subprocess.run(
        ["dotnet", "csharpier", "format", "--write-stdout", "--stdin-path", str(repo / "Block.cs")],
        input="class Block\n{\n" + body + "}\n",
        capture_output=True,
        text=True,
        encoding="utf-8",
        cwd=repo,
        check=False,
    )
    if done.returncode or not done.stdout.startswith("class Block\n{\n"):
        print("FAILED", f.name, done.stdout[:200], done.stderr[:400])
        failed = True
        continue
    new = done.stdout[len("class Block\n{\n") :].rstrip("\n")
    assert new.endswith("}")
    new = new[:-1]
    for i, markup in enumerate(held):
        token = f"MARKUP{i}".ljust(len(markup), "_")
        assert new.count(token) == 1
        new = new.replace(token, markup)
    changed = new != m.group(1)
    print("changed" if changed else "same   ", f.name)
    if changed:
        f.write_text(text[: m.start(1)] + new + text[m.end(1) :], encoding="utf-8", newline="\n")

sys.exit(failed)
