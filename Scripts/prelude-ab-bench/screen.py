#!/usr/bin/env python3
"""screen.py <jobs.json> <outdir> [a b [aa]] [--seed 1]: which programs does a prelude change reach?

Reads run.py output at one seed for two preludes (default master and pr). A VC is reached when
its resource counts differ; every other VC got identical SMT. Lists the reached programs, whether
they contain a map/imap comprehension themselves, and verdict changes at each VC's limit. With
aa, a second run of a's prelude (such as master2), it also marks the jobs whose VCs differ between
two runs of the same input: their reach is no evidence. At seed 0, Dafny's default, a program's
Boogie output can change between identical runs; a nonzero seed makes runs nearly reproducible."""
import argparse, collections, csv, glob, json, os, re
from align import comparable, misaligned
from corpus import declared_limits, vc_limit

ap = argparse.ArgumentParser()
ap.add_argument("jobs"); ap.add_argument("outdir")
ap.add_argument("a", nargs="?", default="master"); ap.add_argument("b", nargs="?", default="pr")
ap.add_argument("aa", nargs="?")
ap.add_argument("--seed", default="0")
args = ap.parse_args()
outdir, a, b, aa = args.outdir, args.a, args.b, args.aa
jobs = {j["id"]: j for j in json.load(open(args.jobs))}
esc = {j.replace("/", "__").replace(":", "--"): j for j in jobs}
COMP = re.compile(r"\bi?map\s+[A-Za-z_][\w'?]*\s*(?::|<-|\||,)")

res = collections.defaultdict(dict)
for path in glob.glob(os.path.join(outdir, "*.csv")):
    stem, p, s = os.path.basename(path)[:-4].rsplit("@", 2)
    if p in (a, b, aa) and s == args.seed and stem in esc:
        res[esc[stem]][p] = {r["TestResult.DisplayName"]: (r["TestResult.Outcome"], int(r["TestResult.ResourceCount"]))
                             for r in csv.DictReader(open(path))}

def has_comp(job):
    files = [os.path.join(jobs[job]["cwd"], x) for x in jobs[job]["args"] if x.endswith(".dfy") and not x.startswith("-")]
    f = [x for x in jobs[job]["args"] if x.startswith("--filter-position=")]
    if f:  # a project: the filtered file
        files = [os.path.join(jobs[job]["cwd"], f[0].split("=", 1)[1])]
    return any(COMP.search(re.sub(r"//[^\n]*", "", open(x, encoding="utf-8-sig", errors="replace").read())) for x in files)

done = [j for j in res if a in res[j] and b in res[j]]
reached, noisy, total_vcs, flips, unpaired = {}, {}, 0, [], collections.Counter()
differ = lambda x, y: [n for n in set(x) | set(y) if x.get(n, (None, -1))[1] != y.get(n, (None, -1))[1]]
for j in done:
    ra, rb = res[j][a], res[j][b]
    bad = misaligned(ra, rb)  # batch N names different assertions in the two runs: leave those VCs out
    if bad:
        unpaired[j] = sum(1 for n in set(ra) | set(rb) if not comparable(n, bad))
        ra = {n: r for n, r in ra.items() if comparable(n, bad)}
        rb = {n: r for n, r in rb.items() if comparable(n, bad)}
    total_vcs += len(ra)
    if differ(ra, rb):
        reached[j] = differ(ra, rb)
    if aa in res[j] and differ(ra, res[j][aa]):
        noisy[j] = differ(ra, res[j][aa])
    lims = declared_limits(jobs[j])
    ok = lambda r, n: n in r and r[n][0] == "Passed" and r[n][1] <= vc_limit(jobs[j], lims, n)
    flips += [(j, n) for n in set(ra) | set(rb) if ok(ra, n) != ok(rb, n)]

print(f"{len(done)} jobs screened ({len(jobs) - len(done)} not run), {total_vcs} VCs; "
      f"{sum(map(len, reached.values()))} VCs in {len(reached)} jobs reached by {a} -> {b}")
for j in sorted(reached):
    notes = ("" if has_comp(j) else "   (no comprehension in its own source)") + \
            (f"   (A/A: {len(noisy[j])} VCs differ too)" if j in noisy else "")
    print(f"  {j}: {len(reached[j])} VCs{notes}")
if aa:
    print(f"{len(noisy)} jobs differ between two runs of {a} ({a} vs {aa}); "
          f"{len(set(reached) - set(noisy))} of the reached jobs do not")
if unpaired:
    print(f"{sum(unpaired.values())} batch VCs in {len(unpaired)} jobs left out: their implementations have different batch "
          f"counts under {a} and {b} (align.py lists them)")
print("verdict changes at each VC's limit:", flips or "none")
