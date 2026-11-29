// RUN: %run --target cs "%s" --input %S/ExternNewtypeMembers-externs/Digit.cs > "%t"
// RUN: %exits-with 3 %build --target java "%s" >> "%t"
// RUN: %exits-with 3 %build --target js "%s" >> "%t"
// RUN: %exits-with 3 %build --target py "%s" >> "%t"
// RUN: %exits-with 3 %build --target go "%s" >> "%t"
// RUN: %diff "%s.expect" "%t"

newtype Digit = x: int | 0 <= x < 10 {
  function {:extern} Successor(): int
}

method Main() {
  var d: Digit := 7;
  print d.Successor(), "\n";
}
