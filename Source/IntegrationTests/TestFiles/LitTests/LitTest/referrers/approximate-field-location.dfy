// RUN: %exits-with 2 %resolve --referrers --type-system-refresh "%s" > "%t"
// RUN: %exits-with 2 %resolve --referrers --type-system-refresh=false --general-newtypes=false "%s" >> "%t"
// RUN: %diff "%s.expect" "%t"

// ~ applies only to numeric literals, which a field location is not
class Test {
  var x: int

  method M() {
    ghost var a := ~`x;  // error: not a numeric literal
  }
}

method N(t: Test) {
  ghost var b := ~t`x;  // error: not a numeric literal
  ghost var c := ~ t`x;  // error: not a numeric literal
}
