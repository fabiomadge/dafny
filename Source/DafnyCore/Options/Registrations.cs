using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Dafny.Compilers;
using Microsoft.Dafny.Plugins;

namespace Microsoft.Dafny;

/// <summary>
/// The classes in DafnyCore that declare options or errors register them, in their RegisterOptions and RegisterErrors
/// methods, with OptionRegistry, DafnyOptions' legacy option registries and ErrorRegistry. Those registries call
/// Ensure before they are read, so what they contain does not depend on which classes some code used first, or on
/// which thread.
/// </summary>
public static class Registrations {

  public static readonly IReadOnlyList<Action> All = [
    CommonOptionBag.RegisterOptions,
    BoogieOptionBag.RegisterOptions,
    DeveloperOptionBag.RegisterOptions,
    DafnyFile.RegisterOptions,
    DafnyProject.RegisterOptions,
    DafnyCore.Snippets.RegisterOptions,
    Auditor.Auditor.RegisterOptions,
    Printer.RegisterOptions,
    PrintStmt.RegisterOptions,
    Function.RegisterOptions,
    MethodOrFunction.RegisterOptions,
    MethodOrConstructor.RegisterOptions,
    ModuleDefinition.RegisterOptions,
    IExecutableBackend.RegisterOptions,
    GoBackend.RegisterOptions,
    JavaBackend.RegisterOptions,
    PythonBackend.RegisterOptions,
    RustBackend.RegisterOptions,
    InternalDocstringRewritersPluginConfiguration.RegisterOptions,
    RunAllTestsMainMethod.RegisterOptions,
    GenericErrors.RegisterErrors,
    ParseErrors.RegisterErrors,
    ResolutionErrors.RegisterErrors,
    GeneratorErrors.RegisterErrors,
  ];

  private static readonly Lock RegistrationLock = new();
  private static volatile bool registered;
  private static bool registering;

  public static void Ensure() {
    if (registered) {
      return;
    }
    lock (RegistrationLock) {
      // When a registration reads a registry, this thread re-enters; it reads what is registered so far.
      if (registered || registering) {
        return;
      }
      registering = true;
      try {
        foreach (var register in All) {
          register();
        }
        registered = true;
      }
      finally {
        registering = false;
      }
    }
  }
}
