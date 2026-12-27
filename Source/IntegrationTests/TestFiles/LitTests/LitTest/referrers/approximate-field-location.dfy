// RUN: %exits-with 2 %resolve --referrers --type-system-refresh "%s" > "%t"
// RUN: %exits-with 2 %resolve --referrers --type-system-refresh=false --general-newtypes=false "%s" >> "%t"
// RUN: %diff "%s.expect" "%t"

// ~ applies only to numeric literals, which a field location is not
class Test {
  var x: int
}

method M(t: Test) {
  ghost var a := ~t`x;  // error: not a numeric literal
}
