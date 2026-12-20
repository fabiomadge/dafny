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
predicate Increasing(a: seq<int>) {
  forall i :: 0 <= i < |a| - 1 ==>
    assert true by {
      var k := 1;
      assert a[i + k] == a[i + 1];
    }
    a[i] <= a[i + 1]
}
