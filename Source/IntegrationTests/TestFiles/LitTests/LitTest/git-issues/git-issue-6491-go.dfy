// RUN: %run --target go "%s" --input %S/Inputs/BoxPkg.go --input %S/Inputs/Lids.go > "%t"
// RUN: %diff "%s.expect" "%t"

// Objects of classes implemented in Go stay apart in a set even when their fields are equal: box,
// whose Go type is capitalized, occurs only as an element type, Go creates the Cells, which Dafny
// code holds only as `object`, and Lid's module is not compiled. Equal values of an extern type
// still merge.
module {:extern "BoxPkg"} BoxPkg {
  class box { }
  method {:extern} TwoBoxes() returns (s: set<box>)

  class Cell { }
  method {:extern} {:axiom} MakeCell() returns (o: object)
    ensures fresh(o)

  type {:extern} Value(==)
  function {:extern} MakeValue(b: bool): Value
}

module {:compile false} Lids {
  class {:extern} Lid {
    constructor {:extern} ()
  }
}

module Repro {
  import opened BoxPkg
  import Lids

  method Run() {
    var boxes := TwoBoxes();
    print |boxes|, "\n";

    var c := new Lids.Lid();
    var d := new Lids.Lid();
    assert |{c, d}| == 2;
    print |{c, d}|, "\n";

    var v := MakeValue(true);
    var w := MakeValue(true);
    assert |{v, w}| == 1;
    print |{v, w}|, "\n";
  }
}

method Main() {
  var a := BoxPkg.MakeCell();
  var b := BoxPkg.MakeCell();
  assert |{a, b}| == 2;
  print |{a, b}|, "\n";
  Repro.Run();
}
