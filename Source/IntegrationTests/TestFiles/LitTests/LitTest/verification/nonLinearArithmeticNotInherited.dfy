// RUN: %verify --cores 1 "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

// The solver process that verifies Trivial with nonlinear arithmetic disabled goes on to verify
// ProductOfPositives, which needs nonlinear arithmetic, so it must get it back.

@DisableNonlinearArithmetic
module A {
  lemma Trivial(x: int)
    ensures x + 0 == x
  {}
}

module B {
  lemma ProductOfPositives(x: int, y: int)
    requires 0 < x && 0 < y
    ensures 0 < x * y
  {}
}
