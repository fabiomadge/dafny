// RUN: %resolve --allow-warnings --print "%t.dfy" "%s" > "%t"
// RUN: %exits-with 4 %verify --allow-warnings "%s" >> "%t"
// RUN: %exits-with 4 %verify --allow-warnings "%t.dfy" >> "%t"
// RUN: %diff "%s.expect" "%t"

// An opaque block without a body assumes its ensures clauses. It may change the mutable variables that they
// mention, and it has the same effect on the heap as an opaque block with a body.

class Cell {
  var data: int
}

method IssueExample(s: int) returns (r: int) {
  r := s;
  opaque
    ensures s < r
  assert s < r;
}

method ModifiesClause(s: int, c: Cell, d: Cell) returns (r: int)
  requires c != d && c.data == 5 && d.data == 5
  modifies c, d
{
  r := s;
  opaque
    modifies d
    ensures s < r
  assert c.data == 5;
  assert d.data == 5; // error: the block may have changed d
}

method ModifiesNothing(s: int, c: Cell) returns (r: int)
  requires c.data == 5
  modifies c
{
  r := s;
  opaque
    modifies {}
    ensures s < r
  assert c.data == 5;
}

method OnlyMentionedVariables(s: int) returns (r: int) {
  var y := 1;
  r := s;
  opaque
    ensures s < r
  assert y == 1;
  assert r == s; // error: the block may have changed r
}

method AssignedOnlyIfSaid(s: int) returns (r: int) {
  opaque
    ensures s < r // error: r has no value
}

method Assigned(s: int) returns (r: int)
  ensures s < r
{
  opaque
    ensures assigned(r) && s < r
}

method Allocates() returns (o: Cell)
  ensures fresh(o)
{
  opaque
    ensures assigned(o) && fresh(o)
}

method NotVacuous() returns (o: Cell) {
  opaque
    ensures assigned(o) && fresh(o)
  assert false; // error
}

method FollowedByBlock(s: int) returns (r: int) {
  r := s;
  opaque
    ensures s < r
  {
    r := s + 1;
  }
}

class Counter {
  var count: int

  constructor (start: int) {
    count := start;
    opaque
      ensures assigned(count)
    new;
    assert count == start; // error: before new;, the block may have changed count
  }
}

ghost method InGhostCode(s: int) returns (r: int)
  ensures s < r
{
  opaque
    ensures assigned(r) && s < r
}

// The statement after a block without a body starts right after its last clause
method EnsuresEndsInLiteral(s: set<Cell>, x: Cell) returns (r: set<Cell>)
  modifies x
{
  r := {};
  opaque
    ensures r == set c | c in s && c.data == 0
  x.data := 1;
}

datatype Color = Red | Green

method EnsuresEndsInMatch(color: Color) returns (r: int) {
  r := 0;
  match color
  case Red =>
    opaque
      ensures (match color case Red => r == 1 case Green => r == 2)
  case Green =>
    r := 2;
}
