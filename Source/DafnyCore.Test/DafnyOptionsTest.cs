using System.CommandLine;
using System.Runtime.Loader;
using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DafnyOptionsTest {

  [Fact]
  public void OldParserAppliesLegacyDefaultsBeforeCommonOptionBagIsUsed() {
    Assert.True(ParseInFreshDafnyCore([], typeof(CommonOptionBag), nameof(CommonOptionBag.TypeSystemRefresh)));
  }

  [Fact]
  public void OldParserRecognizesLegacyOptionsOfClassesNotUsedYet() {
    Assert.True(ParseInFreshDafnyCore(["/readsClausesOnMethods:1"], typeof(MethodOrConstructor),
      nameof(MethodOrConstructor.ReadsClausesOnMethods)));
  }

  [Fact]
  public void CreateUsingOldParserRejectsArgumentsItCannotParse() {
    Assert.Throws<ArgumentException>(() => DafnyOptions.CreateUsingOldParser(TextWriter.Null, null, "-noSuchOption"));
  }

  /// <summary>
  /// The registered options are static state, so this parses the arguments in a second copy of DafnyCore, in which
  /// nothing has been used yet, and returns the value of the given Boolean option.
  /// </summary>
  private static bool ParseInFreshDafnyCore(string[] arguments, System.Type optionDeclarer, string optionField) {
    var context = new AssemblyLoadContext("DafnyCore with fresh static state", isCollectible: true);
    try {
      var core = context.LoadFromAssemblyPath(typeof(DafnyOptions).Assembly.Location);
      var optionsType = core.GetType(typeof(DafnyOptions).FullName!)!;
      var options = optionsType.GetMethod(nameof(DafnyOptions.CreateUsingOldParser))!
        .Invoke(null, [TextWriter.Null, null, arguments]);
      var option = core.GetType(optionDeclarer.FullName!)!.GetField(optionField)!.GetValue(null);
      var get = optionsType.GetMethods().Single(method => method.Name == nameof(DafnyOptions.Get) &&
        method.IsGenericMethodDefinition &&
        method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(Option<>));
      return (bool)get.MakeGenericMethod(typeof(bool)).Invoke(options, [option])!;
    }
    finally {
      context.Unload();
    }
  }
}
