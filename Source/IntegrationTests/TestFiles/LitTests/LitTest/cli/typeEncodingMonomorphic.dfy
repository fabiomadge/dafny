// RUN: %exits-with 4 %verify --type-encoding monomorphic --isolate-assertions "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

// Verification under Boogie's monomorphic type encoding, in which every value has the solver sort of its type.

// Generic code: values of a type parameter are boxes.
datatype List<T> = Nil | Cons(head: T, tail: List<T>)

function Length<T>(xs: List<T>): nat {
  match xs
  case Nil => 0
  case Cons(_, tail) => 1 + Length(tail)
}

lemma LengthOfCons<T>(x: T, xs: List<T>)
  ensures Length(Cons(x, xs)) == Length(xs) + 1
{
}

method Boxes(s: seq<int>, b: seq<bool>)
  requires |s| == 3 && s[0] == 0 && s[1] == 1 && s[2] == 2 && |b| == 1
{
  var t := s + s;
  assert t[4] == 1;
  assert b[0] || !b[0];
}

// A hidden function's definition stays out of the proof until it is revealed.
function Secret(x: int): int { x + 1 }

method Hidden() {
  hide *;
  if (*) {
    assert Secret(1) == 2; // error: Secret is hidden
  } else {
    reveal Secret;
    assert Secret(1) == 2;
  }
}

// An extreme predicate without parameters: its prefix predicate axioms bind no variables.
least predicate Always() { true }

lemma UseAlways()
  ensures Always()
{
}
