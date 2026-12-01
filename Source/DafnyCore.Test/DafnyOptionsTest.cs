using System.CommandLine;
using System.Runtime.Loader;
using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DafnyOptionsTest {

  /// <summary>
  /// Static constructors register the legacy options, once per process, so this test loads a second copy of
  /// DafnyCore, in which nothing has used CommonOptionBag yet.
  /// </summary>
  [Fact]
  public void OldParserAppliesLegacyDefaultsBeforeCommonOptionBagIsUsed() {
    var context = new AssemblyLoadContext("DafnyCore with fresh static state", isCollectible: true);
    try {
      var core = context.LoadFromAssemblyPath(typeof(DafnyOptions).Assembly.Location);
      var optionsType = core.GetType(typeof(DafnyOptions).FullName!)!;
      var options = optionsType.GetMethod(nameof(DafnyOptions.CreateUsingOldParser))!
        .Invoke(null, [TextWriter.Null, null, Array.Empty<string>()]);
      var typeSystemRefresh = core.GetType(typeof(CommonOptionBag).FullName!)!
        .GetField(nameof(CommonOptionBag.TypeSystemRefresh))!.GetValue(null);
      var get = optionsType.GetMethods().Single(method => method.Name == nameof(DafnyOptions.Get) &&
        method.IsGenericMethodDefinition &&
        method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(Option<>));

      Assert.True((bool)get.MakeGenericMethod(typeof(bool)).Invoke(options, [typeSystemRefresh])!);
    }
    finally {
      context.Unload();
    }
  }
}
