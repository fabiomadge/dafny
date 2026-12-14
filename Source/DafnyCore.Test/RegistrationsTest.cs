using System.Collections;
using System.CommandLine;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.Dafny;

namespace DafnyCore.Test;

/// <summary>
/// Other tests may already have registered everything, so each case loads its own copy of DafnyCore, in which no
/// class has been used yet.
/// </summary>
public class RegistrationsTest {

  [Theory]
  [InlineData(nameof(OptionRegistry.CheckOptionsAreKnown))]
  [InlineData(nameof(OptionRegistry.GlobalCheck))]
  [InlineData(nameof(OptionRegistry.GlobalOptions))]
  [InlineData(nameof(OptionRegistry.ModuleOptions))]
  [InlineData(nameof(OptionRegistry.TranslationOptions))]
  [InlineData(nameof(ErrorRegistry.GetAction))]
  [InlineData(nameof(ErrorRegistry.GetDetail))]
  [InlineData(nameof(DafnyOptions.CreateUsingOldParser))]
  [InlineData(nameof(DafnyOptions.ApplyBinding))]
  [InlineData(nameof(DafnyFile.CreateAndValidate))]
  public async Task ReadingARegistryRegistersEverythingFirst(string reader) {
    var core = FreshDafnyCore();
    await Read(core, reader);

    var other = FreshDafnyCore();
    foreach (var register in RegistrationMethods(other)) {
      register.Invoke(null, null);
    }

    Assert.Empty(Registered(other).Except(Registered(core)));
  }

  [Fact]
  public void StaticConstructorsRegisterNothing() {
    var core = FreshDafnyCore();
    foreach (var type in core.GetTypes().Where(type => !type.ContainsGenericParameters && type.Name != nameof(Registrations))) {
      RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }

    Assert.Empty(Registered(core));
  }

  [Fact]
  public async Task WhatIsRegisteredDoesNotDependOnTheClassesUsedFirst() {
    var core = FreshDafnyCore();
    await Read(core, nameof(DafnyOptions.CreateUsingOldParser));

    var other = FreshDafnyCore();
    foreach (var type in new[] { typeof(MethodOrConstructor), typeof(ModuleDefinition), typeof(RunAllTestsMainMethod) }) {
      RuntimeHelpers.RunClassConstructor(Copy(other, type).TypeHandle);
    }
    await Read(other, nameof(DafnyOptions.CreateUsingOldParser));

    Assert.Equal(Registered(core), Registered(other));
  }

  private static async Task Read(Assembly core, string reader) {
    var unregistered = new Option<bool>("--unregistered");
    object? Call(System.Type type, object? instance, object?[] arguments) =>
      Copy(core, type).GetMethod(reader)!.Invoke(instance, arguments);
    switch (reader) {
      case nameof(OptionRegistry.CheckOptionsAreKnown):
        Call(typeof(OptionRegistry), null, [Array.Empty<Option>()]);
        break;
      case nameof(OptionRegistry.GlobalCheck):
        Call(typeof(OptionRegistry), null, [unregistered]);
        break;
      case nameof(ErrorRegistry.GetAction) or nameof(ErrorRegistry.GetDetail):
        Call(typeof(ErrorRegistry), null, ["unregistered"]);
        break;
      case nameof(DafnyOptions.CreateUsingOldParser):
        Call(typeof(DafnyOptions), null, [TextWriter.Null, null, Array.Empty<string>()]);
        break;
      case nameof(DafnyOptions.ApplyBinding):
        Call(typeof(DafnyOptions), NewOptions(core), [unregistered]);
        break;
      case nameof(DafnyFile.CreateAndValidate): {
          var options = NewOptions(core);
          var reporter = Activator.CreateInstance(Copy(core, typeof(BatchErrorReporter)), options);
          var fileSystem = Copy(core, typeof(OnDiskFileSystem)).GetField(nameof(OnDiskFileSystem.Instance))!.GetValue(null);
          // An unknown extension, so that only the registries are consulted.
          var files = (IAsyncEnumerable<object>)Call(typeof(DafnyFile), null, [fileSystem, reporter, options,
            new Uri("file:///unregistered.unknown"), null, false, null])!;
          await files.GetAsyncEnumerator().MoveNextAsync();
          break;
        }
      default:
        Copy(core, typeof(OptionRegistry)).GetProperty(reader)!.GetValue(null);
        break;
    }
  }

  private static object NewOptions(Assembly core) =>
    Activator.CreateInstance(Copy(core, typeof(DafnyOptions)), TextReader.Null, TextWriter.Null, TextWriter.Null)!;

  private static Assembly FreshDafnyCore() =>
    new AssemblyLoadContext("DafnyCore with fresh static state").LoadFromAssemblyPath(typeof(DafnyOptions).Assembly.Location);

  private static System.Type Copy(Assembly core, System.Type type) => core.GetType(type.FullName!)!;

  /// <summary>
  /// The methods that fill the registries, all of which Registrations calls.
  /// </summary>
  private static IEnumerable<MethodInfo> RegistrationMethods(Assembly core) =>
    core.GetTypes().SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
      .Where(method => method.Name is "RegisterOptions" or "RegisterErrors" or "RegisterEmbeddedFiles");

  /// <summary>
  /// Every entry of the registries, in the order of the legacy options' registry, the only ordered one.
  /// </summary>
  private static IEnumerable<string> Registered(Assembly core) {
    (System.Type Type, string Field, bool Ordered)[] registries = [
      (typeof(DafnyOptions), "legacyUis", true),
      (typeof(DafnyOptions), "legacyBindings", false),
      (typeof(OptionRegistry), "OptionScopes", false),
      (typeof(ErrorRegistry), "errorDetailMap", false),
      (typeof(DafnyFile), "ExternallyVisibleEmbeddedFiles", false),
    ];
    foreach (var (type, field, ordered) in registries) {
      var registry = Copy(core, type).GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
      var entries = (registry is IDictionary dictionary ? dictionary.Keys : (IEnumerable)registry).Cast<object>()
        .Select(entry => $"{type.Name}.{field}: {entry}");
      foreach (var entry in ordered ? entries : entries.Order(StringComparer.Ordinal)) {
        yield return entry;
      }
    }
  }
}
