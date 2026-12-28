// RUN: %testDafnyForEachResolver --expect-exit-code=2 "%s"

datatype Dt = A | B(x: int) | B(y: int)  // error: duplicate constructor name
datatype Et = C?(z: int) | D(z: int)  // error: constructor name ends with '?'

// The invalid constructor is UpdateD's only candidate, which needs no test, and UpdateE's first, which needs one
function UpdateD(d: Dt): Dt {
  d.(y := 3)
}

function UpdateE(e: Et): Et {
  e.(z := 0)
}
