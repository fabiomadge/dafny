#!/usr/bin/env python3
"""compare.py <jobs.json> <outdir> a b [--seeds 1,2,3] [--aa DIR] [--show 15]

Compares any two variants of run.py's output (two preludes, two binaries, two flag sets), which
report.py cannot: it needs the variants to be called master and pr.
- VCs are paired by display name and seed. Batch VCs of an implementation whose batch counts differ
  between a and b at that seed are left out and counted (align.py): their names do not pair them.
- Verdicts are read at each VC's limit (corpus.py's declared_limits/vc_limit), per seed. A VC
  *loses* when a passes at a majority of the seeds and b at a minority, *gains* the other way round;
  "every seed" counts those that flip at all of them.
- Costs: over VCs that pass under both variants at every seed, the ratio b/a of the total, the
  geomean of per-VC ratios (mean RU over seeds), and the geomean of per-program geomeans, with 95%
  bootstrap intervals that resample programs.
- --aa DIR: a second, unchanged run of the same variants into DIR (an A/A control). For each variant
  and seed present in both directories it reports how many VCs got a different resource count and
  how many changed verdict between identical runs: the noise floor of the verdicts above."""
import argparse, collections, json, math, os, random, statistics as st, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpus import declared_limits, vc_limit
from align import comparable, load, misaligned

ap = argparse.ArgumentParser()
ap.add_argument("jobs"); ap.add_argument("outdir"); ap.add_argument("a"); ap.add_argument("b")
ap.add_argument("--seeds", default="1"); ap.add_argument("--aa"); ap.add_argument("--show", type=int, default=15)
args = ap.parse_args()
A, B, seeds = args.a, args.b, args.seeds.split(",")
jobs = {j["id"]: j for j in json.load(open(args.jobs))}
esc = {j.replace("/", "__").replace(":", "--"): j for j in jobs}
res = load(args.outdir, (A, B), seeds, esc)
ok = lambda r, lim: r[0] == "Passed" and r[1] <= lim

recs, skipped, bad_impls, runs_missing = [], 0, 0, 0
for job in sorted(res):
    lims = declared_limits(jobs[job])
    have = [s for s in seeds if s in res[job].get(A, {}) and s in res[job].get(B, {})]
    if len(have) < len(seeds):
        runs_missing += 1
        continue
    bad = {s: misaligned(res[job][A][s], res[job][B][s]) for s in have}
    bad_impls += len(set().union(*bad.values()))
    names = set.intersection(*(set(res[job][A][s]) & set(res[job][B][s]) for s in have))
    for n in names:
        if not all(comparable(n, bad[s]) for s in have):
            skipped += 1
            continue
        lim = vc_limit(jobs[job], lims, n)
        ra, rb = [res[job][A][s][n] for s in have], [res[job][B][s][n] for s in have]
        recs.append({"job": job, "vc": n, "lim": lim, "a": ra, "b": rb,
                     "pa": sum(ok(r, lim) for r in ra), "pb": sum(ok(r, lim) for r in rb)})

k = len(seeds)
loss = [r for r in recs if 2 * r["pa"] > k and 2 * r["pb"] < k]
gain = [r for r in recs if 2 * r["pb"] > k and 2 * r["pa"] < k]
every = lambda rs, x, y: [r for r in rs if r[x] == k and r[y] == 0]
print(f"{A} -> {B}, seeds {','.join(seeds)}: {len(res)} jobs ({runs_missing} lack a run), {len(recs)} VCs paired; "
      f"{skipped} batch VCs left out of {bad_impls} implementations whose batch counts differ")
print(f"  verdicts: {len(loss)} lose ({len(every(loss, 'pa', 'pb'))} at every seed), "
      f"{len(gain)} gain ({len(every(gain, 'pb', 'pa'))} at every seed)")

mean = lambda rs: st.mean(x[1] for x in rs)
proofs = [r for r in recs if r["pa"] == k and r["pb"] == k and mean(r["a"]) > 0 and mean(r["b"]) > 0]
by = collections.defaultdict(lambda: [0.0, 0.0, 0.0, 0])
for r in proofs:
    m, p = mean(r["a"]), mean(r["b"])
    agg = by[r["job"].split(":")[0]]
    agg[0] += m; agg[1] += p; agg[2] += math.log(p / m); agg[3] += 1
progs = list(by.values())
stat = lambda smp: (sum(x[1] for x in smp) / sum(x[0] for x in smp), math.exp(sum(x[2] for x in smp) / sum(x[3] for x in smp)),
                    math.exp(st.mean(x[2] / x[3] for x in smp)))
if progs:
    random.seed(1)
    point = stat(progs)
    draws = [stat([random.choice(progs) for _ in progs]) for _ in range(1000)]
    ci = [sorted(d[i] for d in draws) for i in range(3)]
    fmt = lambda i: f"x{point[i]:.3f} [{ci[i][25]:.3f}, {ci[i][974]:.3f}]"
    print(f"  cost over {len(proofs)} VCs passing everywhere ({len(progs)} programs): total {fmt(0)}, "
          f"geomean per VC {fmt(1)}, per program {fmt(2)}")
for title, rs, x, y in (("losses", loss, "a", "b"), ("gains", gain, "b", "a")):
    if rs:
        print(f"  {title} (passes out of {k}, mean RU):")
    for r in sorted(rs, key=lambda r: -mean(r[y]))[:args.show]:
        lim = "none" if r["lim"] == float("inf") else f"{r['lim']/1e6:.0f}M"
        print(f"    {r['job']} | {r['vc']} | lim {lim} | {A} {r['pa']}/{k} {mean(r['a'])/1e6:.1f}M | "
              f"{B} {r['pb']}/{k} {mean(r['b'])/1e6:.1f}M")

if args.aa:
    print(f"A/A: {args.outdir} against {args.aa}")
    res2 = load(args.aa, (A, B), seeds, esc)
    for p in (A, B):
        for s in seeds:
            pairs = [(job, n, res[job][p][s][n], res2[job][p][s][n]) for job in res2 if s in res2[job].get(p, {})
                     and s in res.get(job, {}).get(p, {}) for n in set(res[job][p][s]) & set(res2[job][p][s])]
            if not pairs:
                continue
            diff = [x for x in pairs if x[2][1] != x[3][1]]
            flips = [x for x in pairs if ok(x[2], vc_limit(jobs[x[0]], declared_limits(jobs[x[0]]), x[1]))
                     != ok(x[3], vc_limit(jobs[x[0]], declared_limits(jobs[x[0]]), x[1]))]
            logs = sorted(abs(math.log(max(x[3][1], 1) / max(x[2][1], 1))) for x in diff)
            q = lambda f: math.exp(logs[min(len(logs) - 1, int(f * len(logs)))]) if logs else 1
            print(f"  {p} seed {s}: {len(pairs)} VCs, {len(diff)} with another resource count "
                  f"({len({x[0] for x in diff})} jobs; ratio median x{q(0.5):.2f}, 90% x{q(0.9):.2f}, max x{q(1.0):.1f}), "
                  f"{len(flips)} verdict changes")
            for x in sorted(flips, key=lambda x: -max(x[2][1], x[3][1]))[:args.show]:
                print(f"    {x[0]} | {x[1]} | {x[2][0]} {x[2][1]/1e6:.1f}M vs {x[3][0]} {x[3][1]/1e6:.1f}M")
