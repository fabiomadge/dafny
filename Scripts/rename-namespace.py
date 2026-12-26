#!/usr/bin/env python3
"""Rename Dafny's .NET namespace Microsoft.Dafny to NEW, and every Microsoft.Dafny.X below it to NEW.X.

usage: rename-namespace.py REPO [NEW]   (NEW defaults to Dafny)

1. Code inside namespace Microsoft.Dafny names other namespaces relative to it: Boogie and BaseTypes are
   Microsoft.Boogie and Microsoft.BaseTypes through the enclosing namespace Microsoft, and Dafny.X is
   Microsoft.Dafny.X. Outside Microsoft those names mean something else (Boogie declares a top-level namespace
   Boogie.Util, and Dafny is DafnyRuntime's namespace), so inside the namespace declarations of the files that
   declare Microsoft.Dafny, and in the Coco grammar and frames that generate such files, the script spells them out
   in code (not in strings or comments).
2. Then it rewrites every git-tracked text file that names the namespace: C# sources, the Coco grammar, frame and
   command lines, the Dafny externs (and the C# generated from them), csproj RootNamespace, the language server's
   log-level overrides, the CI workflow, docs and test expectations.

NEW may be Dafny, which is also DafnyRuntime's namespace, once Dafny's projects reference DafnyRuntime through the
extern alias DafnyRuntime (Source/Directory.Build.targets): otherwise the runtime's types (ISet<T>, Rune, ...) would
shadow, inside namespace Dafny, the System types that Dafny's code imports. Then the C# generated from DafnyCore's
Dafny code aliases Dafny to the runtime, and the parser has a method named Dafny, so those name Dafny's own namespace
as global::Dafny.

It is idempotent. A branch that predates the rename can merge the rename's parent, merge the rename with
`git merge -X ours` (keeping its own deletions), and run this script: every conflict that merge can have is the
rename's, and the script redoes it.
"""
import pathlib
import re
import subprocess
import sys

namespace = re.compile(r"(?<![\w.])Microsoft\.Dafny(?!\w)")
old_declares = re.compile(r"^\s*namespace\s+Microsoft\.Dafny(?![\w])", re.MULTILINE)
siblings = re.compile(r"(?<![\w.:@])(Boogie|BaseTypes)\.(?=[A-Za-z_])")
sibling_usings = re.compile(r"(?<![\w.])using(\s+)(Boogie|BaseTypes)(\s*;)")
self_refs = re.compile(r"(?<![\w.:@])Dafny\.(?=[A-Za-z_])")
self_usings = re.compile(r"(?<![\w.])using(\s+)Dafny(\s*;)")
# Where the code of the files that generate the parser and the scanner enters their namespace.
generators = {"Source/DafnyCore/Dafny.atg": re.compile(r"^COMPILER\b", re.MULTILINE),
              "Source/DafnyCore/Coco/Parser.frame": re.compile(r"-->namespace"),
              "Source/DafnyCore/Coco/Scanner.frame": re.compile(r"-->namespace")}

# Mentions of Microsoft.Dafny that are not Dafny's namespace.
excluded = {
    # A user program that declares its own C# namespace Microsoft.Dafny; it tests extern names, not DafnyCore.
    "Source/IntegrationTests/TestFiles/LitTests/LitTest/git-issues/git-issue-1199.dfy",
    "Source/IntegrationTests/TestFiles/LitTests/LitTest/git-issues/git-issue-1199-extern.cs",
    # History: these describe earlier releases.
    "RELEASE_NOTES.md",
    # This script.
    "Scripts/rename-namespace.py",
}
excluded_prefixes = ("docs/dev/news/",)

new = declares = None


def configure(root, repo=None):
    global new, declares
    if not re.fullmatch(r"[A-Z]\w*(\.[A-Z]\w*)*", root):
        raise SystemExit(f"rename-namespace.py: {root!r} is not a namespace")
    if root == "Dafny" and repo is not None:
        targets = repo / "Source" / "Directory.Build.targets"
        if not targets.exists() or "AliasDafnyRuntime" not in targets.read_text():
            raise SystemExit("rename-namespace.py: renaming to Dafny needs DafnyRuntime behind an extern alias first")
    new = root
    declares = re.compile(rf"^\s*namespace\s+(Microsoft\.Dafny|{re.escape(new)})(?![\w])", re.MULTILINE)


configure("Dafny")


def code_segments(text):
    """Split C# text into (is_code, segment) pairs: strings, chars and comments are not code; the holes of
    interpolated strings are."""
    n = len(text)
    string_start = re.compile(r'(\$+)?(@)?(\$+)?("{3,}|")')

    def literal_start(j):
        if text.startswith("//", j):
            return ("line",)
        if text.startswith("/*", j):
            return ("block",)
        if text[j] == "'":
            return ("char",)
        m = string_start.match(text, j)
        if m and (m.group(1) or m.group(2) or m.group(3) or text[j] == '"'):
            dollars = len(m.group(1) or "") + len(m.group(3) or "")
            quotes = len(m.group(4))
            return ("string", m.end(), bool(m.group(2)) or quotes >= 3, dollars, quotes if quotes >= 3 else 0)
        return None

    def scan_code(j, in_hole):
        segs, start, depth = [], j, 0
        while j < n:
            c = text[j]
            if c == "}" and depth == 0 and in_hole:
                break
            lit = literal_start(j) if c in "\"'@$/" else None
            if lit:
                if j > start:
                    segs.append((True, text[start:j]))
                more, j = scan_literal(j, lit)
                segs += more
                start = j
                continue
            depth += {"{": 1, "}": -1}.get(c, 0)
            j += 1
        if j > start:
            segs.append((True, text[start:j]))
        return segs, j

    def scan_literal(j, lit):
        if lit[0] == "line":
            k = text.find("\n", j)
            k = n if k < 0 else k
            return [(False, text[j:k])], k
        if lit[0] == "block":
            k = text.find("*/", j + 2)
            k = n if k < 0 else k + 2
            return [(False, text[j:k])], k
        if lit[0] == "char":
            k = j + 1
            while k < n and text[k] != "'":
                k += 2 if text[k] == "\\" else 1
            k = min(k + 1, n)
            return [(False, text[j:k])], k
        _, k, verbatim, dollars, raw = lit
        segs, start = [], j
        opener = "{" * max(dollars, 1)
        while k < n:
            c = text[k]
            if raw and text.startswith('"' * raw, k):
                k += raw
                break
            if dollars and text.startswith(opener, k):
                if not raw and text.startswith("{{", k):
                    k += 2
                    continue
                segs.append((False, text[start:k + len(opener)]))
                more, k = scan_code(k + len(opener), True)
                segs += more
                start = k
                k += 1
                continue
            if not verbatim and c == "\\":
                k += 2
                continue
            if not raw and c == '"':
                if verbatim and text.startswith('""', k):
                    k += 2
                    continue
                k += 1
                break
            k += 1
        segs.append((False, text[start:k]))
        return segs, k

    return scan_code(0, False)[0]


def spell_out_relative_names(name, text):
    """Spell out, in the code inside the file's namespace declarations, the names that resolve relative to
    Microsoft.Dafny."""
    m = (generators[name] if name in generators else declares).search(text)
    if not m:
        return text
    head, body = text[:m.start()], text[m.start():]
    # Dafny.X means NEW.X only while the file is still in Microsoft.Dafny; once renamed, Dafny is DafnyRuntime's.
    in_old_namespace = name in generators or bool(old_declares.search(text))

    def fix(segment):
        segment = siblings.sub(r"Microsoft.\1.", segment)
        segment = sibling_usings.sub(r"using\1Microsoft.\2\3", segment)
        if in_old_namespace and new != "Dafny":
            segment = self_refs.sub(new + ".", segment)
            segment = self_usings.sub(rf"using\1{new}\2", segment)
        return segment

    return head + "".join(fix(seg) if code else seg for code, seg in code_segments(body))


def name_own_namespace_globally(name, text):
    """With the root Dafny, the places where Dafny means something else name Dafny's own namespace as global::Dafny:
    the generated C# (where Dafny is aliased to DafnyRuntime's namespace), the externs it comes from, and the code of
    the parser, whose class has a method named Dafny."""
    if "/GeneratedFromDafny/" in name:
        return re.sub(r"(?<![\w.:])Microsoft\.Dafny\.", "global::Dafny.", text)
    if name.endswith(".dfy"):
        return re.sub(r'(\{:extern\s+")Microsoft\.Dafny(?!\w)', r"\1global::Dafny", text)
    if name in generators and name.endswith(".atg"):
        m = generators[name].search(text)
        return text[:m.start()] + re.sub(r"(?<![\w.:])Microsoft\.Dafny\.", "global::Dafny.", text[m.start():]) if m else text
    return text


def rename_text(name, text):
    """The renamed text of the git-tracked file NAME, or TEXT itself if the rename does not touch it."""
    if name in excluded or name.startswith(excluded_prefixes):
        return text
    renamed = text
    if name in generators or name.endswith(".cs"):
        renamed = spell_out_relative_names(name, renamed)
    if new == "Dafny":
        renamed = name_own_namespace_globally(name, renamed)
    # msbuild.yml's coverage filter names one class with the namespace twice, so it never matched.
    return namespace.sub(new, renamed.replace("Microsoft.Dafny.Microsoft.Dafny.", "Microsoft.Dafny."))


if __name__ == "__main__":
    repo = pathlib.Path(sys.argv[1]).resolve()
    configure(sys.argv[2] if len(sys.argv) > 2 else "Dafny", repo)
    # Every file the rename can touch names Microsoft.Dafny or one of the relative names.
    listed = subprocess.run(["git", "-C", str(repo), "grep", "-l", "-z", "-I", "-F",
                             "-e", "Microsoft.Dafny", "-e", "Boogie", "-e", "BaseTypes", "-e", "Dafny."],
                            capture_output=True, check=False).stdout.decode().split("\0")
    changed = 0
    for name in sorted(n for n in listed if n):
        path = repo / name
        with open(path, encoding="utf-8", newline="") as f:
            text = f.read()
        renamed = rename_text(name, text)
        if renamed != text:
            with open(path, "w", encoding="utf-8", newline="") as f:
                f.write(renamed)
            changed += 1
            print(name)
    print(f"{changed} files changed", file=sys.stderr)
