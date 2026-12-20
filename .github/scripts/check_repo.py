#!/usr/bin/env python3
"""Repository hygiene checks. Needs only Python 3 and git, no game files.

Fails when the repository contains:
  - a personal or machine-specific path (/home/<user>/, /media/, C:\\Users\\ ...)
  - an AI attribution line in a file or in any commit message
It also requires LICENSE and README.md, and a MAJOR.MINOR.PATCH plugin version.
"""
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]

# Paths that would reveal where the author builds the project.
PATH_PATTERNS = [
    r"/home/[A-Za-z0-9._-]+/",
    r"/Users/[A-Za-z0-9._-]+/",
    r"/media/[A-Za-z0-9._-]+/",
    r"/mnt/[A-Za-z0-9._-]+/",
    r"[A-Za-z]:\\Users\\",
]
ATTRIBUTION_PATTERNS = [
    r"(?i)co-authored-by",
    r"(?i)generated (with|by) claude",
    r"(?i)\bclaude\b",
    r"(?i)noreply@anthropic\.com",
]
# GameDir.props holds the author's own game path and is ignored by git on purpose.
EXPECTED_FILES = ["LICENSE", "README.md", "src/MoreCannons/Plugin.cs"]
# This file spells out the forbidden patterns, so it cannot scan itself.
SELF = ".github/scripts/check_repo.py"

errors = []


def git(*args):
    return subprocess.run(["git", *args], cwd=ROOT, check=True,
                          capture_output=True, text=True).stdout


def scan(text, patterns, where):
    for number, line in enumerate(text.splitlines(), 1):
        for pattern in patterns:
            if re.search(pattern, line):
                errors.append(f"{where}:{number}: matches {pattern!r}: {line.strip()[:100]}")


def main():
    tracked = [f for f in git("ls-files").splitlines() if f]

    for name in EXPECTED_FILES:
        if name not in tracked:
            errors.append(f"missing required file: {name}")

    for name in tracked:
        if name == SELF:
            continue
        try:
            text = (ROOT / name).read_text(encoding="utf-8")
        except (UnicodeDecodeError, FileNotFoundError):
            continue  # binary or removed file
        scan(text, PATH_PATTERNS + ATTRIBUTION_PATTERNS, name)

    for commit in git("rev-list", "--all").split():
        message = git("log", "-1", "--format=%B", commit)
        scan(message, ATTRIBUTION_PATTERNS, f"commit {commit[:7]}")

    plugin = ROOT / "src/MoreCannons/Plugin.cs"
    if plugin.exists():
        match = re.search(r'Version\s*=\s*"([^"]*)"', plugin.read_text(encoding="utf-8"))
        if not match or not re.fullmatch(r"\d+\.\d+\.\d+", match.group(1)):
            errors.append("Plugin.cs: Version must look like 1.2.3")
        else:
            print(f"plugin version {match.group(1)}")

    if errors:
        print("Repository checks FAILED:")
        for error in errors:
            print("  -", error)
        sys.exit(1)
    print(f"Repository checks passed ({len(tracked)} files, history clean).")


if __name__ == "__main__":
    main()
