// RUN: %testDafnyForEachResolver --expect-exit-code=4 "%s"

// To an importer, a class that an export set provides is an opaque type, and so is its nullable type.
// Calling a member function makes the verifier use both types.

module Counters {
  export provides Counter, Counter.Get, Counter.Bound
  export Revealed reveals Counter, Counter.Get provides Counter.Bound

  class Counter {
    function Get(): int { 3 }
    function Bound(): int ensures Bound() < 10 { 3 }
  }
}

module ProvidedClient {
  import Counters

  method Call(c: Counters.Counter) {
    assert c.Bound() < 10;
    assert c.Get() == 3; // error: the body of Get is not exported
  }

  method TypeOnly(c: Counters.Counter) returns (d: Counters.Counter) {
    d := c;
  }
}

module AnotherProvidedClient {
  import Counters

  method Call(c: Counters.Counter) {
    assert c.Bound() < 10;
  }
}

module RevealedClient {
  import Counters`Revealed

  method Call(c: Counters.Counter, n: Counters.Counter?) {
    assert c.Get() == 3;
    assert c.Bound() < 10;
  }
}

module Shapes {
  export provides Square, Square.Side, Shape, Shape.Area

  trait Polygon { }

  class Square extends Polygon {
    function Side(): int { 2 }
  }

  trait Shape extends object {
    function Area(): int
  }
}

module ShapesClient {
  import Shapes

  method Call(s: Shapes.Square, t: Shapes.Shape) returns (x: int) {
    x := s.Side() + t.Area();
  }
}
