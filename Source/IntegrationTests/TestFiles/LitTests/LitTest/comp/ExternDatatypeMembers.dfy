// RUN: %exits-with 3 %build --target cs "%s" > "%t"
// RUN: %exits-with 3 %build --target java "%s" >> "%t"
// RUN: %exits-with 3 %build --target js "%s" >> "%t"
// RUN: %exits-with 3 %build --target py "%s" >> "%t"
// RUN: %exits-with 3 %build --target go "%s" >> "%t"
// RUN: %diff "%s.expect" "%t"

datatype Pair = Pair(x: int, y: int) {
  function {:extern} Sum(): int
  // Not reported: calls go to Library.Twice, not to Pair
  static function {:extern "Library", "Twice"} Twice(n: int): int
}

codatatype Stream = Cons(head: int, tail: Stream) {
  method {:extern} Print()
}
