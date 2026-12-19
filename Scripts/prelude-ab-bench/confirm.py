#!/usr/bin/env python3
"""confirm.py <jobs.json> <workdir> --variant LABEL=DLL[ EXTRA...] --variant ... [--seed 1] [--shuffles 8]
              [--prelude-dir preludes] [--cap 150e6] JOB VC [JOB VC ...]

Is a per-VC difference between variants the formula, or luck? For each JOB (an id of jobs.json)
and VC (a CSV display name, such as "M (correctness) (assertion batch 3)"), and each variant:
1. verifies the job as run.py does (dafny.sh, <prelude-dir>/LABEL.bpl, Boogie /randomSeed:SEED, the
   variant's DAFNY_DLL and extra flags), restricted with --filter-symbol to the VC's declaration and
   with every solver query logged (--solver-log);
2. picks the VC's log (batch N is split N-1; Dafny writes `_` as `__` and `'` as `_k` in names), cuts
   it after the VC's check, and replays it in a fresh Z3: the in-process and replayed counts can
   differ, because Dafny reuses solver processes across VCs;
3. replays it again under SHUFFLES random orders of its axioms with random function names, the way
   Boogie's seeds perturb a query (Z3's own seed does nothing under Dafny's options).
Prints, per VC and variant, the in-process count, the fresh replay and the shuffles' median, range
and passes at the VC's limit. A difference that survives the shuffles is the formula's."""
import argparse, concurrent.futures as cf, csv, glob, json, os, random, re, shutil, statistics as st, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpus import declared_limits, run_limit, vc_limit

HERE = os.path.dirname(os.path.abspath(__file__))
TOK = re.compile(r'\|[^|]*\||[^\s()|]+|[()]|\s+')


def z3_path(dll):
    """The Z3 that Dafny uses: the z3/bin/z3-* next to the binary, as Dafny looks it up."""
    found = sorted(glob.glob(os.path.join(os.path.dirname(dll), "z3", "bin", "z3-*")))
    return found[-1] if found else shutil.which("z3")


def split_top(text):
    """The top-level s-expressions of an SMT-LIB file (quoted symbols, strings and comments respected)."""
    out, depth, start, i, n = [], 0, None, 0, len(text)
    while i < n:
        c = text[i]
        if c == ';':
            j = text.find('\n', i); i = n if j < 0 else j; continue
        if c == '|':
            i = text.index('|', i + 1) + 1; continue
        if c == '"':
            i += 1
            while text[i] != '"' or (i + 1 < n and text[i + 1] == '"'):
                i += 2 if text[i] == '"' else 1
            i += 1; continue
        if c == '(':
            if depth == 0:
                start = i
            depth += 1
        elif c == ')':
            depth -= 1
            if depth == 0:
                out.append(text[start:i + 1])
        i += 1
    return out


def cut(text, cap):
    """The query up to the VC's check, with the resource limit set to cap."""
    i = text.find('(get-info :rlimit)')
    text = text[:i] + '(get-info :rlimit)\n'
    return re.sub(r'\(set-option :rlimit \d+\)', f'(set-option :rlimit {int(cap)})', text)


def shuffled(text, k):
    """The query with its axioms (the asserts before the VC's push) in a random order after all declarations, and
    every declared function renamed at random."""
    forms = split_top(text)
    push = next(i for i, f in enumerate(forms) if f.startswith('(push'))
    head = [f for f in forms[:push] if not f.startswith('(assert')]
    axioms = [f for f in forms[:push] if f.startswith('(assert')]
    rnd = random.Random(k)
    rnd.shuffle(axioms)
    text = '\n'.join(head + axioms + forms[push:])
    names = re.findall(r'\(declare-fun (\|[^|]*\||[^\s()]+) ', text)
    ren = {n: f'f{x}' for n, x in zip(names, rnd.sample(range(10 ** 9), len(names)))}
    return ''.join(ren.get(m.group(0), m.group(0)) for m in TOK.finditer(text))


def solve(z3, text, path):
    open(path, 'w').write(text)
    r = subprocess.run([z3, path], capture_output=True, text=True)
    os.remove(path)
    res = re.search(r'^(unsat|sat|unknown)', r.stdout, re.M)
    ru = re.search(r'\(:rlimit (\d+)\)', r.stdout)
    return (res.group(1) if res else '?'), (int(ru.group(1)) if ru else -1)


def log_of(logdir, vc):
    """The solver log of a VC display name."""
    m = re.match(r"^(.*?) \((correctness|well-formedness|call|override check)\)(?: \(assertion batch (\d+)\))?$", vc)
    if not m:
        return None
    last = m.group(1).split('.')[-1].replace('_', '__').replace("'", '_k')
    kinds = ('CheckWellFormed__', 'CheckWellformed__') if m.group(2) == 'well-formedness' else ('Impl__',)
    logs = [p for k in kinds for p in glob.glob(os.path.join(logdir, k + '*.smt2'))
            if re.sub(r'(_split\d+)?\.smt2$', '', os.path.basename(p)).endswith(('.' + last, '_' + last))]
    if m.group(3):
        logs = [p for p in logs if p.endswith(f'_split{int(m.group(3)) - 1}.smt2')]
    return logs[0] if len(logs) == 1 else None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('jobs'); ap.add_argument('workdir'); ap.add_argument('pairs', nargs='+')
    ap.add_argument('--variant', action='append', required=True); ap.add_argument('--seed', type=int, default=1)
    ap.add_argument('--shuffles', type=int, default=8); ap.add_argument('--prelude-dir', default=os.path.join(HERE, 'preludes'))
    ap.add_argument('--cap', type=float, default=150e6); ap.add_argument('--resource-limit', default='500e6')
    ap.add_argument('--workers', type=int, default=4)
    a = ap.parse_args()
    jobs = {j['id']: j for j in json.load(open(a.jobs))}
    variants = {}
    for v in a.variant:
        label, spec = v.split('=', 1)
        dll, *extra = spec.split()
        variants[label] = (dll, extra)
    pairs = list(zip(a.pairs[::2], a.pairs[1::2]))
    os.makedirs(a.workdir, exist_ok=True)
    for job_id, vc in pairs:
        job = jobs[job_id]
        lim = vc_limit(job, declared_limits(job), vc)
        print(f'{job_id} | {vc} | limit {"none" if lim == float("inf") else f"{lim / 1e6:.0f}M"}', flush=True)
        for label, (dll, extra) in variants.items():
            d = os.path.join(a.workdir, re.sub(r'[^\w.-]', '_', job_id), label)
            shutil.rmtree(d, ignore_errors=True); os.makedirs(d + '/log')
            cmd = ['bash', os.path.join(HERE, 'dafny.sh'), 'verify', '--prelude', os.path.join(a.prelude_dir, f'{label}.bpl'),
                   f'--resource-limit:{run_limit(job, a.resource_limit)}', '--verification-time-limit:300', '--cores:2',
                   '--log-format', f'csv;LogFileName={d}/run.csv', '--boogie', f'/randomSeed:{a.seed}',
                   '--filter-symbol', vc.split(' (')[0], '--solver-log', d + '/log/@PROC@.smt2'] + job['args']
            env = dict(os.environ, DAFNY_DLL=dll, DAFNY_EXTRA=' '.join(extra))
            subprocess.run(cmd, cwd=job['cwd'], env=env, capture_output=True, text=True)
            rows = {r['TestResult.DisplayName']: r for r in csv.DictReader(open(d + '/run.csv'))} if os.path.exists(d + '/run.csv') else {}
            log = log_of(d + '/log', vc)
            if vc not in rows or not log:
                print(f'  {label:10} not found ({"no CSV row" if vc not in rows else "no single log"})'); continue
            z3 = z3_path(dll)
            text = cut(open(log, errors='replace').read(), max(a.cap, 0))
            fresh = solve(z3, text, d + '/fresh.smt2')
            with cf.ThreadPoolExecutor(a.workers) as ex:
                shuf = list(ex.map(lambda k: solve(z3, shuffled(text, k), f'{d}/shuffle{k}.smt2'), range(1, a.shuffles + 1)))
            passed = lambda r: r[0] == 'unsat' and r[1] <= lim
            row = rows[vc]
            cells = ' '.join(('' if passed(r) else '!') + f'{r[1] / 1e6:.1f}' for r in shuf)
            print(f'  {label:10} in-process {row["TestResult.Outcome"]} {int(row["TestResult.ResourceCount"] or 0) / 1e6:.2f}M | '
                  f'fresh {fresh[0]} {fresh[1] / 1e6:.2f}M | shuffles: {sum(map(passed, shuf))}/{len(shuf)} pass, '
                  f'median {st.median(r[1] for r in shuf) / 1e6:.2f}M | {cells}', flush=True)


if __name__ == '__main__':
    main()
