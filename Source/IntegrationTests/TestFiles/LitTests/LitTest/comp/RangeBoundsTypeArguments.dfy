// NONUNIFORM: Which checks a compiled loop keeps is decided by code that all backends share, so one backend is enough
// RUN: %run --target cs "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

// C<int>.d and D<int>() are 0, while C<Pos>.d and D<Pos>() are 1, so the loops from C<int>.d and D<int>() keep the
// checks of C<Pos>.d <= x and D<Pos>() <= x

type Pos = x: int | x > 0 witness 1

class C<T(0)> {
  static const d: T
}

function D<T(0)>(): T {
  C<T>.d
}

function F(x: int): int { x }

method Main() {
  print set x | C<int>.d <= x < 3 && C<Pos>.d <= x :: F(x), "\n";
  print set x | D<int>() <= x < 3 && D<Pos>() <= x :: F(x), "\n";
}
