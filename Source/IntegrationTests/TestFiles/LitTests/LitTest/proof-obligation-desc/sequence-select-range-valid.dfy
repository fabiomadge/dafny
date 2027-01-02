// RUN: %exits-with 4 %verify --show-proof-obligation-expressions "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

method SequenceSelectRangeValid(s: seq<int>, j: int) {
  var t := s[..j];
}

method SequenceSelectRangeValidWithLowerBound(s: seq<int>, i: int, j: int)
  requires 0 <= i <= |s|
{
  var t := s[i..j];
}

method ArraySelectRangeValid(a: array<int>, j: int) {
  var t := a[..j];
}

method ArraySelectRangeValidWithLowerBound(a: array<int>, i: int, j: int)
  requires 0 <= i <= a.Length
{
  var t := a[i..j];
}

method BitvectorBounds(s: seq<int>, i: bv8, j: bv8)
  requires i as int <= |s|
{
  var t := s[i..j];
}

newtype u8 = x | 0 <= x < 256

method NewtypeUpperBound(s: seq<int>, j: u8) {
  var t := s[..j];
}
