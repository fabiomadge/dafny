using Microsoft.Dafny;

namespace DafnyDriver.Test;

public class HelpTest {

  /// <summary>
  /// Every command line a process parses shares one set of options, so help that shows the hidden ones must leave
  /// them hidden for the next.
  /// </summary>
  [Fact]
  public async Task HelpThatShowsHiddenOptionsLeavesThemHidden() {
    Assert.True(BoogieOptionBag.SolverLog.Hidden);

    Assert.Contains("--solver-log", await Run("verify", DafnyNewCli.ToolchainDebuggingHelpName));
    Assert.DoesNotContain("--solver-log", await Run("verify", "--help"));
    Assert.True(BoogieOptionBag.SolverLog.Hidden);
  }

  private static async Task<string> Run(params string[] arguments) {
    var output = new StringWriter();
    await DafnyNewCli.Execute(TextReader.Null, output, output, arguments);
    return output.ToString();
  }
}
