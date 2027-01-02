// RUN: %exits-with 4 %verify --show-proof-obligation-expressions "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

method SequenceIndex(s: seq<int>, i: int) { var x := s[i]; }
method StringIndex(s: string, i: int) { var x := s[i]; }
method StringSliceLowerBound(s: string, i: int) { var t := s[i..]; }
type Short = s: seq<int> | |s| < 10
method SubsetTypeIndex(s: Short, i: int) { var x := s[i]; }
method SequenceUpdate(s: string, i: int) { var t := s[i := 'a']; }
method BitvectorIndex(s: seq<int>, i: bv8) { var x := s[i]; }
method ArrayIndex(a: array<int>, i: int) { var x := a[i]; }
method MatrixIndex(m: array2<int>, i: int, j: int) { var x := m[i, j]; }
