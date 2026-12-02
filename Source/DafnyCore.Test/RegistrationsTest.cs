using System.Collections;
using System.CommandLine;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.Dafny;

namespace DafnyCore.Test;

/// <summary>
/// Other tests may already have registered everything, so each test loads its own copy of DafnyCore, in which no
/// class has been used yet.
/// </summary>
public class RegistrationsTest {

  [Fact]
  public void EnsureRunsEveryStaticConstructorThatRegisters() {
    var core = FreshDafnyCore();
    Copy(core, typeof(Registrations)).GetMethod(nameof(Registrations.Ensure))!.Invoke(null, null);
    var registered = Registered(core).ToList();
    foreach (var type in core.GetTypes().Where(type => !type.ContainsGenericParameters)) {
      RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }

    Assert.Empty(Registered(core).Except(registered));
  }

  [Theory]
  [InlineData(nameof(OptionRegistry.CheckOptionsAreKnown))]
  [InlineData(nameof(OptionRegistry.GlobalCheck))]
  [InlineData(nameof(OptionRegistry.GlobalOptions))]
  [InlineData(nameof(OptionRegistry.ModuleOptions))]
  [InlineData(nameof(OptionRegistry.TranslationOptions))]
  [InlineData(nameof(ErrorRegistry.GetAction))]
  [InlineData(nameof(ErrorRegistry.GetDetail))]
  [InlineData(nameof(DafnyOptions.CreateUsingOldParser))]
  public void ReadingARegistryRegistersEverythingFirst(string reader) {
    var core = FreshDafnyCore();
    var optionRegistry = Copy(core, typeof(OptionRegistry));
    var errorRegistry = Copy(core, typeof(ErrorRegistry));
    _ = reader switch {
      nameof(OptionRegistry.CheckOptionsAreKnown) => optionRegistry.GetMethod(reader)!.Invoke(null, [Array.Empty<Option>()]),
      nameof(OptionRegistry.GlobalCheck) => optionRegistry.GetMethod(reader)!.Invoke(null, [new Option<bool>("--unregistered")]),
      nameof(ErrorRegistry.GetAction) or nameof(ErrorRegistry.GetDetail) => errorRegistry.GetMethod(reader)!.Invoke(null, ["unregistered"]),
      nameof(DafnyOptions.CreateUsingOldParser) => Copy(core, typeof(DafnyOptions)).GetMethod(reader)!
        .Invoke(null, [TextWriter.Null, null, Array.Empty<string>()]),
      _ => optionRegistry.GetProperty(reader)!.GetValue(null)
    };
    var registered = Registered(core).ToList();
    Copy(core, typeof(Registrations)).GetMethod(nameof(Registrations.Ensure))!.Invoke(null, null);

    Assert.Empty(Registered(core).Except(registered));
  }

  private static Assembly FreshDafnyCore() =>
    new AssemblyLoadContext("DafnyCore with fresh static state").LoadFromAssemblyPath(typeof(Registrations).Assembly.Location);

  private static System.Type Copy(Assembly core, System.Type type) => core.GetType(type.FullName!)!;

  private static IEnumerable<string> Registered(Assembly core) {
    (System.Type Type, string Field)[] registries = [
      (typeof(DafnyOptions), "legacyUis"),
      (typeof(DafnyOptions), "legacyBindings"),
      (typeof(OptionRegistry), "OptionScopes"),
      (typeof(ErrorRegistry), "errorDetailMap"),
      (typeof(DafnyFile), "ExternallyVisibleEmbeddedFiles"),
    ];
    foreach (var (type, field) in registries) {
      var registry = Copy(core, type).GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
      foreach (var entry in registry is IDictionary dictionary ? dictionary.Keys : (IEnumerable)registry) {
        yield return $"{type.Name}.{field}: {entry}";
      }
    }
  }
}
