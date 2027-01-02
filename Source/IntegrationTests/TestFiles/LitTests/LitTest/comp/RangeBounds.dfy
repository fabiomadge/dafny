// RUN: %testDafnyForEachCompiler --refresh-exit-code=0 "%s"

// The method bodies of S, M, Lo, Hi and Items print a letter for each call. A compiled loop calls them once for its
// bounds, and not again for the conditions that these bounds guarantee.

function S(k: int): seq<int> { [k, k + 1, k + 2] } by method { print "S"; return [k, k + 1, k + 2]; }
function M(k: int): map<int, int> { map[k := 0, k + 1 := 0, k + 2 := 0] } by method { print "M"; return map[k := 0, k + 1 := 0, k + 2 := 0]; }
function Lo(k: int): int { k } by method { print "L"; return k; }
function Hi(k: int): int { k + 3 } by method { print "H"; return k + 3; }
function F(x: int): int { x }
function G(x: int): int { x + 1 }
function Front(a: array2<int>): int
  reads a
{
  if a.Length0 == 2 && a.Length1 == 4 && 0 <= a[0, 0] + a[1, 0] <= 4 then a[0, 0] + a[1, 0] else 0
}

class Box {
  function Items(): seq<int> { [1, 2, 3] } by method { print "I"; return [1, 2, 3]; }
  method Run() {
    Check("x in this.Items()", (set x | x in Items() :: x) == {1, 2, 3});
  }
}

method Check(name: string, b: bool) {
  expect b;
  print " ", name, "\n";
}

method Main() {
  var k := 1;
  Check("x in m", (set x | x in M(k) :: x) == {1, 2, 3});
  Check("x in m.Keys", (set x | x in M(k).Keys :: x) == {1, 2, 3});
  Check("0 <= i < |s|", (set i | 0 <= i < |S(k)| :: F(i)) == {0, 1, 2});
  Check("lo < i <= hi", (set i | Lo(k) < i <= Hi(k) :: F(i)) == {2, 3, 4});
  Check("i >= lo, hi > i", (set i | i >= Lo(k) && Hi(k) > i :: F(i)) == {1, 2, 3});
  Check("lo <= i < hi - 1", (set i | Lo(k) <= i < Hi(k) - 1 :: F(i)) == {1, 2});
  Check("map comprehension", (map x | x in S(k) :: x) == map[1 := 1, 2 := 2, 3 := 3]);
  Check("exists", exists x | x in S(k) :: true);
  Check("forall", forall x :: x in S(k) ==> x > 0);
  var y :| y in S(k) && y > 2;
  Check("assign such that", y == 3);
  var z :| z in S(k);
  Check("assign such that, nothing left to check", z in [1, 2, 3]);
  var box := new Box;
  box.Run();
  var a := new int[5];
  forall i | Lo(k) <= i < Hi(k) {
    a[i] := 1;
  }
  Check("forall statement", a[..] == [0, 1, 1, 1, 0]);

  // Checks that stay
  var s1, s2, m := {1, 2, 3}, {2, 3}, map[1 := 2, 2 := 3];
  Check("x in s2, bound s1", (set x | x in s1 && x in s2 :: x) == {2, 3});
  Check("i < F(2), bound F(3)", (set i | 0 <= i < F(3) && i < F(2) :: F(i)) == {0, 1});
  Check("i < F(2), bound G(2)", (set i | 0 <= i < G(2) && i < F(2) :: F(i)) == {0, 1});
  Check("x in m.Values, bound m.Keys", (set x | x in m.Keys && x in m.Values :: x) == {2});
  Check("i < |s1| - 1, bound |s1| + 1", (set i | 0 <= i < |s1| + 1 && i < |s1| - 1 :: F(i)) == {0, 1});
  Check("x in s[..1], bound s[1..]", (set x | x in S(k)[1..] && x in S(k)[..1] :: x) == {});
  Check("c in a verbatim string", (set c | c in "\n" && c in @"\n" :: c) == {});
  Check("i <= E, bound E + 2", (set i | 0 <= i < F(3) + 2 && i <= F(3) :: F(i)) == {0, 1, 2, 3});
  Check("j < E, bound E of i", (set i, j | 0 <= i < F(2) && 0 <= j < 3 && j < F(2) :: 10 * F(i) + F(j)) == {0, 1, 10, 11});
  // The loop over j evaluates Front(h) again for i == 1, after the assignment to h[0, 0]
  var h := new int[2, 4]((i, j) => if i == 0 && j == 0 then 1 else 0);
  forall i, j | 0 <= i < 2 && 0 <= j < Front(h) {
    h[i, j] := if i == 0 then 3 else -2;
  }
  Check("forall statement whose range reads the heap", h[0, 0] == 3 && h[1, 0] == -2 && h[1, 1] == 0);
  // In Go, the loops over these bounds also yield values outside them: values of multiplicity 0 in a multiset, and the
  // upper bound of integers bounded only from above
  var ms := multiset{1, 1, 2, 3}[1 := 0];
  Check("x in a multiset", !(exists x | x in ms :: x < 2));
  var neg :| neg < 0;
  Check("neg < 0 without a lower bound", neg < 0);
  // After j < i is dropped, 10 / i > 0 mentions only i but stays in the loop over j, which is empty for i == 0
  Check("j < i ==> 10 / i > 0", (set i, j | 0 <= i < 3 && 0 <= j < i && (j < i ==> 10 / i > 0) :: 10 * F(i) + F(j)) == {10, 20, 21});
}
