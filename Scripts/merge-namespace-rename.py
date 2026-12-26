#!/usr/bin/env python3
"""Bring the current branch across the commit that renamed the Microsoft.Dafny namespace.

usage: merge-namespace-rename.py RENAME   (run it at the root of a clean checkout of the branch)

RENAME is the rename commit on master. The script
1. merges RENAME's parent; if that merge conflicts, it stops so that you resolve and commit it, and then you run the
   script again;
2. merges RENAME itself, taking this branch's side of every conflict and keeping this branch's deletions: with its
   parent merged, every conflict left is the rename's, so this branch's side is the right content with the old names;
3. runs RENAME's rename-namespace.py over the result, which gives that content the new names, and commits the merge.
"""
import os
import subprocess
import sys
import tempfile


def git(*args, check=True):
    p = subprocess.run(["git", *args], capture_output=True, text=True)
    if check and p.returncode != 0:
        sys.exit(f"git {' '.join(args)} failed:\n{p.stdout}{p.stderr}")
    return p


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    rename = git("rev-parse", "--verify", sys.argv[1] + "^{commit}").stdout.strip()
    parent = git("rev-parse", rename + "^").stdout.strip()
    if git("status", "--porcelain", "--untracked-files=no").stdout.strip():
        sys.exit("merge-namespace-rename.py: commit or stash your changes first")
    if git("merge-base", "--is-ancestor", rename, "HEAD", check=False).returncode == 0:
        sys.exit("merge-namespace-rename.py: this branch already contains the rename")

    if git("merge-base", "--is-ancestor", parent, "HEAD", check=False).returncode != 0:
        merged = git("merge", "--no-edit", parent, check=False)
        if merged.returncode != 0:
            sys.exit("merge-namespace-rename.py: merging the rename's parent conflicts; resolve those conflicts, "
                     "commit, and run this script again")

    git("merge", "--no-ff", "--no-commit", "-X", "ours", rename, check=False)
    for path in git("diff", "--name-only", "--diff-filter=U").stdout.split():
        stages = {line.split()[2] for line in git("ls-files", "-u", "--", path).stdout.splitlines()}
        if "2" not in stages:
            git("rm", "-q", "--", path)  # this branch deleted it; the rename only edited it
        elif "3" not in stages:
            git("add", "--", path)  # the rename deleted it, which it never does; keep this branch's copy
        else:
            sys.exit(f"merge-namespace-rename.py: {path} still conflicts; resolve it, then run the rename script "
                     "and commit the merge")

    with tempfile.TemporaryDirectory() as tmp:
        script = os.path.join(tmp, "rename-namespace.py")
        with open(script, "w", encoding="utf-8") as f:
            f.write(git("show", f"{rename}:Scripts/rename-namespace.py").stdout)
        root = subprocess.run(["git", "rev-parse", "--show-toplevel"], capture_output=True, text=True).stdout.strip()
        subprocess.run([sys.executable, "-I", script, root, "Dafny"], check=True)
    git("add", "-u")
    git("commit", "--no-edit")
    print(f"merged {rename[:10]}; build the branch before pushing")


if __name__ == "__main__":
    main()
