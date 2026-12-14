// RUN: rm -rf "%S/docs5"
// RUN: %baredafny doc --file-name "relative=%S" --output:"%S/docs5" "%s" > "%t"
// RUN: %diff "%s.expect" "%t"
// RUN: %OutputCheck --file-to-check "%S/docs5/Test_13716.html" "%s"
// CHECK: From file: Test.dfy

module Test {}
