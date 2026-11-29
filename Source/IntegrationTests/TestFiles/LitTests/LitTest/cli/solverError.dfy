// RUN: %exits-with 4 %verify --solver-option O:smt.bogus=1 "%s" > "%t"
// RUN: %OutputCheck --file-to-check "%t" "%s"
// CHECK-L: Verification inconclusive (M)
// CHECK-NEXT-L: Related message: the solver reported: unknown parameter 'bogus'
method M(x: int) ensures x + 1 > x {}
