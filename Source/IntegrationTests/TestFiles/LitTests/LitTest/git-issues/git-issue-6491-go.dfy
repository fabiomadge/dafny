// RUN: %run --target go "%s" --input %S/Inputs/BoxPkg.go > "%t"
// RUN: %diff "%s.expect" "%t"

// A set keeps distinct objects of an extern module's class apart even when
// their fields are equal, but merges structurally equal values of an extern
// type. Box is not marked {:extern} and occurs in Main only as an element type.
module {:extern "BoxPkg"} BoxPkg {
  class Box { }
  method {:extern} TwoBoxes() returns (s: set<Box>)

  type {:extern} Value(==)
  function {:extern} MakeValue(b: bool): Value
}

module Repro {
  import opened BoxPkg

  method Main() {
    var boxes := TwoBoxes();
    print |boxes|, "\n";

    var v := MakeValue(true);
    var w := MakeValue(true);
    assert |{v, w}| == 1;
    print |{v, w}|, "\n";
  }
}
