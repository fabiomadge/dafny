using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DefaultOptionsTest {

  /// <summary>
  /// Tests that share a process read DafnyOptions.Default, and DooFileTest, for one, prepares a solver with the options
  /// it reads there. What one reader changes must not reach the next.
  /// </summary>
  [Fact]
  public void ChangesToTheDefaultOptionsReachNoOtherReader() {
    var first = DafnyOptions.Default;
    first.Set(CommonOptionBag.WarnShadowing, true);
    first.ProverOptions.Add("O:smt.random_seed=1");

    var second = DafnyOptions.Default;
    Assert.False(second.Get(CommonOptionBag.WarnShadowing));
    Assert.DoesNotContain("O:smt.random_seed=1", second.ProverOptions);
  }
}
