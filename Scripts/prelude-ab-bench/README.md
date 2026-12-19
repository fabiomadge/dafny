# Prelude A/B benchmark

Measures how a change to `DafnyPrelude.bpl` affects verification cost, by verifying the same
programs with one Dafny binary and swapping only the prelude (`--prelude`). Written to evaluate
dafny-lang/dafny#6539, which weakens the `Map#Glue`/`IMap#Glue` element axioms; the corpus and
the prelude variants are specific to that change, the runner, screen, classifier and report are not.

## Running it

```sh
dotnet build Source/Dafny/Dafny.csproj                 # the binary under test: Binaries/Dafny.dll
cd Scripts/prelude-ab-bench
python3 preludes.py --master origin/master --pr 074e49a64   # writes preludes/*.bpl
python3 synth.py                                       # writes synth/*.dfy

# 1. Screen: what does the change reach? Every lit test and standard-library file at one nonzero
#    seed, with an A/A run (master2) that marks the programs whose costs differ between identical runs.
python3 corpus.py work/screen.json litall stdall
python3 run.py work/screen.json work/screen --preludes master,master2,pr --seeds 1
python3 screen.py work/screen.json work/screen master pr master2 --seed 1

# 2. Classify the reached VCs: does their SMT contain the changed axiom, or is it only reordered?
python3 classify.py <reached-jobs.json> work/classes

# 3. Measure: several seeds, the controls, the alternatives.
python3 corpus.py work/jobs.json                       # lit, std, synth and unionfind jobs
python3 run.py work/jobs.json work/out --preludes master,master2,pr,pointwise,placebo,domguard --seeds 0,1,2,3,4,5,6,7
python3 report.py work/jobs.json work/out work/report.md work/vcs.csv --classes=work/classes/classes.csv
```

To compare two variants that are not preludes, such as two type encodings of one binary
(`DAFNY_EXTRA="--boogie /typeEncoding:m"` passes extra flags to every run), name each run by its
own label and compare the labels:

```sh
python3 run.py work/jobs.json work/out --preludes a,m --seeds 1,2,3     # one DAFNY_EXTRA per label
python3 run.py work/jobs.json work/aa --preludes a,m --seeds 1          # the same again: an A/A control
python3 align.py work/jobs.json work/out a m --seed 1                   # implementations whose batches differ
python3 compare.py work/jobs.json work/out a m --seeds 1,2,3 --aa work/aa
python3 confirm.py work/jobs.json work/confirm a m 'lit/x.dfy:refresh' 'M' 'M (correctness)'  # fresh replays
```

`run.py` resumes: it skips (job, prelude, seed) runs whose CSV exists, and kills a run after
`--run-timeout` seconds. `dafny.sh` runs `Binaries/Dafny.dll` (override with `DAFNY_DLL`) with core
dumps off; without `--solver` Dafny uses the `z3` next to it. To compare translators rather than
preludes, run each binary into the same output directory under its own name: `DAFNY_DLL=<binary>
run.py … --prelude-dir <dir> --preludes pr` reads `<dir>/pr.bpl`. `report.py` needs `master` and
`pr`; it reports a `placebo`, `master2` or any other variant when there are runs of it. `classify.py` keeps its solver logs
under `--log-root` (default `$TMPDIR/pab`), which must be short: Boogie shortens a log's name once
the whole path reaches 180 characters, and a shortened name no longer says which VC it is.

## What it measures, and what can go wrong

- **Controls.** `master2` is master again: its runs measure nondeterminism across processes (an
  A/A test). `placebo` flips the old axiom's equation: the same meaning in different text.
  `pointwise` is the PR's quantifier without its guard, keeping master's meaning, so master ->
  pointwise is what the PR's *shape* costs and pointwise -> pr what its *guard* costs.
- **Reach is not what the source mentions, and depends on the seed.** At seed 0, Dafny's
  default, a prelude change reorders the SMT of VCs that do not use the changed axiom, which
  moves their cost like any perturbation. #6539's seed-0 screen found cost changes in 76 lit and
  standard-library jobs, many without a map comprehension, and `classify.py` (one solver log per
  procedure, `--solver-log <dir>/@PROC@.smt2`) showed that most of those VCs never contain the
  axiom: 694 such VCs changed at seed 0. At each of seeds 1 to 7 the change moved the same 1,365
  or so VCs with the axiom, and 0 to 7 without it, no more than the A/A run. Seed 0 is also where
  identical runs differ most, from the order in which Boogie emits declarations: of the 192
  measured jobs, 27 differ between two runs of master at seed 0, and at most 7 at any other seed.
  So screen at a nonzero seed, with an A/A run, and classify the SMT; don't grep sources.
- **A screen only covers what runs.** `corpus.py` turns each lit test's first RUN line into
  `verify` flags. 25 of the 1,946 jobs still cannot run that way (tests of `build`, `run`, the
  auditor, formatting, or of CLI errors); none contains a comprehension.
- **VCs are not independent.** One program can contribute most of the VCs (`UnionFind.dfy`: 69%
  of #6539's affected proofs). The report's intervals resample programs, and "per program"
  weighs each program once; a VC-level bootstrap is several times too confident.
- **Seeds.** Each run repeats for Boogie `/randomSeed` 0 (Dafny's default) and up; heavy VCs vary
  a lot across seeds (for #6539, a median coefficient of variation of 0.18 among VCs over 1M, and
  0.68 at the 90th percentile), so a single seed shows brittleness, not cause. Boogie's seed
  renames and reorders the input as well as reseeding Z3. Under the options Dafny gives Z3
  (`auto_config false`, `smt.case_split 3`, ...), Z3's seed does nothing at all: 7 logged VCs, from
  0.05M to 100M+, cost exactly the same at Z3 seeds 1 to 6. So sampling seeds means re-running
  Boogie, or reordering and renaming a logged query (`confirm.py` does that). (`dafny
  measure-complexity --mutations` repeats in one process, but crashed on key-expression map
  comprehensions until the projection functions stopped being cached on the AST.)
- **Replays.** A logged query usually replays in a fresh Z3 to the same resource count (60 of 60
  sampled for #6539), which makes one VC easy to study without Dafny. Not always: Dafny reuses each
  solver process for many VCs, and a VC's cost can depend on what that process solved before.
  `Std.Base64.EncodeDecodeRecursively` batch 24 cost 23M in-process and 0.07M replayed. `confirm.py`
  re-checks a verdict change by fresh replays under several reorderings before it is trusted.
- **Batch numbers.** Comparing two binaries, translators or encodings, an isolated assertion is
  paired with its counterpart by its display name, "(assertion batch N)", which is a position. If
  one variant has more batches in an implementation, every later N names different assertions in
  the two runs. Boogie's monomorphizer used to cause exactly that, by turning definite-assignment
  assertions that are trivially true into proof obligations. `align.py` lists the implementations
  whose batch counts differ, and `screen.py` and `compare.py` leave their batch VCs out.
- **Stability.** The report counts *flaky* VCs (some seeds pass at the job's limit, others do
  not) and each VC's cost spread per prelude, next to the A/A and placebo controls, so that a
  change that makes proofs brittle shows up even when their mean cost does not move.
- **Costs.** Resource counts from `--log-format csv`, under a 500M/300 s cap so that costs above
  the tests' own limits are measured; verdicts are read at each job's limit (50M lit/synth/external,
  5M standard library), or at a declaration's own (`{:resource_limit}`, `@ResourceLimit`, `{:rlimit}`,
  a time-limit multiplier; a limit of 0 is none). Dafny multiplies the cap by a declaration's `{:timeLimitMultiplier N}` into
  a 32-bit `{:rlimit}`, and aborts when that overflows, so such programs run under (2^31 - 1)/N.
  Durations are recorded but taken under load: identical SMT gave durations within about ±5%, and
  log RU tracked log time with a correlation of 0.96.
- **Corpus.** Lit tests are regression tests, mostly tiny; `synth.py`'s programs are written to
  stress the change and are reported apart. External programs make the result less about
  Dafny's own tests: `corpora/` lists Kondo's protocol proofs and DafnyBench's programs.

## Results for #6539

`results/series/README.md` compares the author's six sibling PRs, #6540 to #6545, which are
reviewed in `results/pr65NN/REVIEW.md` and benchmarked as binaries as well as preludes.

`results/pr6539/REVIEW.md` is the review these results informed. `v2/` holds the current run:
reports, per-VC data, classifications and raw CSVs for Z3 4.16.0 (the version CI uses) and Z3
5.1.0. `report-z3-4.16.0.md` covers all 80 programs; the `-63-programs` report and the Z3 5.1.0
one cover the 63 measured under all six preludes. `v1/` is the first run, whose corpus was
selected by grepping and whose intervals resampled VCs; it is kept for its raw data.
