// RUN: %exits-with 4 %verify "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

// An opaque block without a modifies clause has the frame of the enclosing context:
// its body may modify what that context may, and nothing else changes.

class Cell {
  var data: int
}

method KeepsWhatTheMethodCannotModify(c: Cell, d: Cell)
  requires c != d && d.data == 5
  modifies c
{
  opaque {
    c.data := 1;
  }
  assert d.data == 5;
  assert c.data == 1; // error: c is in the frame, so the block may have changed it
}

method NothingToModify(c: Cell)
  requires c.data == 5
{
  opaque {
    assert c.data == 5;
  }
  assert c.data == 5;
}

method OnlyALocal(c: Cell) returns (r: int)
  requires c.data == 5
{
  opaque
    ensures r == 1
  {
    r := 1;
  }
  assert c.data == 5;
}

method LoopFrame(c: Cell, d: Cell, n: nat)
  requires c != d
  modifies c, d
{
  d.data := 5;
  var i := 0;
  while i < n
    invariant 0 <= i <= n && d.data == 5
    modifies c
  {
    opaque {
      c.data := i;
    }
    i := i + 1;
  }
}

method OpaqueBlockFrame(c: Cell, d: Cell)
  requires c != d
  modifies c, d
{
  d.data := 5;
  opaque
    modifies c
    ensures d.data == 5
  {
    opaque {
      c.data := 1;
    }
  }
}

method Allocates() returns (o: Cell)
  ensures fresh(o)
{
  opaque
    ensures fresh(o)
  {
    o := new Cell;
  }
}

method ObjectAllocatedEarlier() {
  var o := new Cell;
  o.data := 1;
  opaque {
    o.data := 2;
  }
  assert o.data == 1; // error: the method allocated o, so o is in its frame
}

method Set(c: Cell)
  modifies c
{
  c.data := 2;
}

method CallInBlock(c: Cell)
  modifies c
{
  c.data := 1;
  opaque {
    Set(c);
  }
  assert c.data == 1; // error
}

iterator Yields(c: Cell, d: Cell) yields (x: int)
  requires c != d
  reads c
  modifies c
{
  var v := d.data;
  opaque {
    yield;
  }
  assert d.data == v; // error: the caller may have changed d during the yield
}
