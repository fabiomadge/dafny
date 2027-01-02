// RUN: %testDafnyForEachCompiler "%s"

// Only C# compiles fp32 and fp64. Here fp64 is only the inferred type of the literals in a constant's initializer.
const Exact: bool := ~0.1 + ~0.2 == ~0.3

method Main() {
  print Exact, "\n";
}
