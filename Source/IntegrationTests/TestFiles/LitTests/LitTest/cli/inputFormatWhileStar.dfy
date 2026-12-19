// RUN: %tobinary %s > %t.dbin
// RUN: %verify --input-format Binary --stdin < %t.dbin > %t
// RUN: %diff "%s.expect" "%t"

method Bounded() {
  var i := 0;
  while *
    invariant 0 <= i <= 10
    decreases 10 - i
  {
    if i == 10 {
      break;
    }
    i := i + 1;
  }
}
