// RUN: %exits-with 4 %verify "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

datatype Instr = Branch(m: nat)

predicate WellTyped(ii: seq<Instr>, typing: seq<nat>) {
  forall pc :: 0 <= pc < |ii| ==>
    match ii[pc]
    case Branch(n) =>
      typing[pc + n] == typing[pc] // error: index out of range
}

// A variable declared in a statement
predicate NonNegative(a: seq<int>, b: seq<bool>)
  requires |b| == |a|
{
  forall i :: 0 <= i < |a| - 1 ==>
    assert true by {
      var k := 1;
      assert a[i + k] == a[i + k];
    }
    b[i] ==> a[i] >= 0
}

datatype D = A(n: nat) | B(m: nat)

function G(i: nat, n: nat): nat {
  if i == 0 then n else G(i - 1, n)
}

// G(i, n) uses the variable of a case
ghost predicate Constant(d: D) {
  forall i: nat :: match d case A(n) => G(i, n) == n case B(m) => true
}

// G(i, 0) loops with G(i + n, 0), so the induction hypothesis has no trigger
lemma {:induction i} Induction(i: nat, d: D)
  ensures match d case A(n) => G(i, 0) <= G(i + n, 0) case B(m) => true
{
  if d.A? {
    Same(i, 0);
    Same(i + d.n, 0);
  }
}

lemma Same(i: nat, n: nat)
  ensures G(i, n) == n
{
}
