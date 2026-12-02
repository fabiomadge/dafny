using System.Runtime.Loader;
using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DafnyOptionsTest {

  /// <summary>
  /// Other tests may already have registered the legacy options, so this test loads a second copy of DafnyCore, in
  /// which no class that registers them has been used yet, and parses an option of each such class.
  /// </summary>
  [Fact]
  public void OldParserKnowsLegacyOptionsBeforeTheirClassesAreUsed() {
    var core = new AssemblyLoadContext("DafnyCore with fresh static state")
      .LoadFromAssemblyPath(typeof(DafnyOptions).Assembly.Location);
    var errors = new StringWriter();
    core.GetType(typeof(DafnyOptions).FullName!)!.GetMethod(nameof(DafnyOptions.CreateUsingOldParser))!
      .Invoke(null, [errors, null, new[] {
        "-typeSystemRefresh:1", "-readsClausesOnMethods:1", "-legacyModuleNames:1", "-legacyDataConstructors:1",
        "-runAllTests:1"
      }]);

    Assert.Equal("", errors.ToString());
  }
}
