using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Dafny;
using Type = Microsoft.Dafny.Type;

namespace DafnyCore.Test;

public class QuantifiedVarTest {
  [Fact]
  public void ExtractSingleRangeKeepsNoVariableAlive() {
    var variable = ExtractRangeWithANestedBinder();
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    Assert.False(variable.IsAlive);
  }

  [Fact]
  public void ExtractSingleRangeRunsConcurrently() {
    const int threadCount = 8;
    const int rounds = 20_000;
    using var start = new Barrier(threadCount);
    var failures = new ConcurrentBag<Exception>();
    var threads = Enumerable.Range(0, threadCount).Select(_ => new Thread(() => {
      start.SignalAndWait();
      try {
        for (var i = 0; i < rounds; i++) {
          ExtractRangeWithANestedBinder();
        }
      } catch (Exception e) {
        failures.Add(e);
      }
    })).ToList();
    threads.ForEach(thread => thread.Start());
    threads.ForEach(thread => thread.Join());
    Assert.Empty(failures);
  }

  /// Extracts the range of `x | exists y :: true`, which clones y, and returns a weak reference to y.
  [MethodImpl(MethodImplOptions.NoInlining)]
  private static WeakReference ExtractRangeWithANestedBinder() {
    var y = new BoundVar(Token.NoToken, "y", Type.Int);
    var range = new ExistsExpr(Token.NoToken, [y], null, Expression.CreateBoolLiteral(Token.NoToken, true), null);
    var x = new QuantifiedVar(Token.NoToken, "x", Type.Int, null, range);
    QuantifiedVar.ExtractSingleRange([x], out _, out _);
    return new WeakReference(y);
  }
}
