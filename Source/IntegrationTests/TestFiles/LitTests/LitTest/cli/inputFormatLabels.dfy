// RUN: %tobinary %s > %t.dbin
// RUN: %verify --check-source-location-consistency --input-format Binary --stdin < %t.dbin > %t
// RUN: %diff "%s.expect" "%t"
// RUN: %verify %s > %t.source
// RUN: %diff "%s.expect" "%t.source"

method Find(a: array<int>, x: int) returns (i: int)
  ensures 0 <= i <= a.Length
  ensures i < a.Length ==> a[i] == x
{
  i := 0;
  label Search:
  while i < a.Length
    invariant 0 <= i <= a.Length
  {
    if a[i] == x {
      break Search;
    }
    i := i + 1;
  }
}
