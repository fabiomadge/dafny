// RUN: %testDafnyForEachResolver --expect-exit-code=2 "%s"

datatype Dt = A | B(x: int) | B(y: int)  // error: duplicate constructor name
datatype Et = C?(z: int) | D(z: int)  // error: constructor name ends with '?'

// Each update can result in the constructor with the invalid name: as the only or as the first candidate
function UpdateD(d: Dt): Dt {
  d.(y := 3)
}

function UpdateE(e: Et): Et {
  e.(z := 0)
}
