#!/usr/bin/env python3
"""align.py <jobs.json> <outdir> a b [--seed 1]: are the VCs of two variants comparable by name?

A CSV names an isolated assertion by its position, "M (correctness) (assertion batch N)". If one
variant gives an implementation more or fewer batches, as a different translator or type encoding
can (Boogie's monomorphizer once turned trivially true assertions into proof obligations), batch N
of one variant is no longer batch N of the other, and every per-VC comparison after the first
extra batch compares different assertions. This lists the implementations whose batch counts
differ, per job; screen.py, compare.py and report.py leave their batch VCs out of per-VC results.
Equal counts do not prove alignment, but no shift has been seen with equal counts."""
import argparse, collections, csv, glob, json, os, re

BATCH = re.compile(r"^(.*) \(assertion batch (\d+)\)$")


def implementation(name):
    """The implementation of a VC display name, and its batch number (None for a VC that is not a batch)."""
    m = BATCH.match(name)
    return (m.group(1), int(m.group(2))) if m else (name, None)


def batch_counts(rows):
    """implementation -> number of batch VCs, from {display name: ...}."""
    c = collections.Counter()
    for n in rows:
        impl, k = implementation(n)
        if k is not None:
            c[impl] += 1
    return c


def misaligned(rows_a, rows_b):
    """The implementations whose batch counts differ between two runs of one job."""
    ca, cb = batch_counts(rows_a), batch_counts(rows_b)
    return {i for i in set(ca) | set(cb) if ca.get(i, 0) != cb.get(i, 0)}


def comparable(name, bad):
    """Whether a VC can be compared by name, given its job's misaligned implementations."""
    impl, k = implementation(name)
    return k is None or impl not in bad


def load(outdir, variants, seeds, esc):
    """job -> variant -> seed -> {display name: (outcome, resource count)}, for the given variants and seeds."""
    res = collections.defaultdict(lambda: collections.defaultdict(dict))
    for path in glob.glob(os.path.join(outdir, "*.csv")):
        stem, p, s = os.path.basename(path)[:-4].rsplit("@", 2)
        if p in variants and s in seeds and stem in esc:
            res[esc[stem]][p][s] = {r["TestResult.DisplayName"]: (r["TestResult.Outcome"], int(r["TestResult.ResourceCount"] or 0))
                                    for r in csv.DictReader(open(path))}
    return res


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("jobs"); ap.add_argument("outdir"); ap.add_argument("a"); ap.add_argument("b")
    ap.add_argument("--seed", default="1")
    args = ap.parse_args()
    jobs = {j["id"]: j for j in json.load(open(args.jobs))}
    esc = {j.replace("/", "__").replace(":", "--"): j for j in jobs}
    res = load(args.outdir, (args.a, args.b), (args.seed,), esc)
    total = 0
    for job in sorted(res):
        if args.a in res[job] and args.b in res[job]:
            ra, rb = res[job][args.a][args.seed], res[job][args.b][args.seed]
            bad = misaligned(ra, rb)
            ca, cb = batch_counts(ra), batch_counts(rb)
            for i in sorted(bad):
                total += 1
                print(f"{job}: {i}: {ca.get(i, 0)} batches under {args.a}, {cb.get(i, 0)} under {args.b}")
    print(f"{total} implementations with different batch counts")
