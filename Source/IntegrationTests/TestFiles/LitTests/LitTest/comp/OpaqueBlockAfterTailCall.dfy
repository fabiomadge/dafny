// RUN: %testDafnyForEachCompiler "%s"

// An opaque block whose statements are all ghost compiles to nothing, so it may follow a tail call

method {:tailrecursion} Count(n: nat, acc: nat) returns (r: nat)
  ensures r == n + acc
{
  if n == 0 {
    return acc;
  }
  r := Count(n - 1, acc + 1);
  opaque {
    assert r == n + acc;
  }
}

method Main() {
  var r := Count(3, 0);
  print r, "\n";
}
