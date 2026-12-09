"""Builds the manual into wwwroot/docs for the BuildManual target in the csproj.

The project builds two target frameworks at once, and each one runs this
step. MkDocs empties wwwroot/docs before it writes, so two builds running
together could wipe the folder while the other build was reading it
("No file exists for the asset ... wwwroot\\docs\\404.html").

So this script holds a lock file while it works. The second build waits for
the first, then sees the stamp is newer than every source file and does
nothing. The stamp is written last, so a half-built folder never looks
up to date.

Usage: python scripts/manual/build_manual.py <stamp file>
"""

import os
import subprocess
import sys
import time

SOURCES = ["mkdocs.yml", os.path.join("scripts", "manual", "hooks.py")]
SOURCE_DIRS = ["manual"]
SITE_INDEX = os.path.join("wwwroot", "docs", "index.html")


def newest_source_time():
    newest = 0.0
    for path in SOURCES:
        if os.path.exists(path):
            newest = max(newest, os.path.getmtime(path))
    for top in SOURCE_DIRS:
        for root, _dirs, files in os.walk(top):
            for name in files:
                newest = max(newest, os.path.getmtime(os.path.join(root, name)))
    return newest


def up_to_date(stamp):
    if not (os.path.exists(stamp) and os.path.exists(SITE_INDEX)):
        return False
    return os.path.getmtime(stamp) >= newest_source_time()


def lock(handle):
    if os.name == "nt":
        import msvcrt
        while True:
            try:
                msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
                return
            except OSError:
                time.sleep(0.2)
    else:
        import fcntl
        fcntl.flock(handle.fileno(), fcntl.LOCK_EX)


def main():
    if len(sys.argv) != 2:
        print("usage: build_manual.py <stamp file>", file=sys.stderr)
        return 2
    stamp = sys.argv[1]
    os.makedirs(os.path.dirname(os.path.abspath(stamp)), exist_ok=True)

    with open(stamp + ".lock", "a+") as handle:
        lock(handle)
        if up_to_date(stamp):
            return 0
        result = subprocess.run([sys.executable, "-m", "mkdocs", "build", "-q"])
        if result.returncode != 0:
            return result.returncode
        with open(stamp, "w") as f:
            f.write("built\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
