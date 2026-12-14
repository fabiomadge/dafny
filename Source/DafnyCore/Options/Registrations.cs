using System.Diagnostics;
using Microsoft.Dafny.Compilers;
using Microsoft.Dafny.Plugins;

namespace Microsoft.Dafny;

/// <summary>
/// Fills the registries of DafnyCore: DafnyOptions' legacy options and bindings, OptionRegistry, ErrorRegistry and
/// DafnyFile's embedded files. The registration methods below run once, in this order, when the first registry is read,
/// since every registry calls Ensure first; readers on other threads wait for them. So what the registries contain, and
/// in which order, does not depend on which classes some code used before. Static constructors register nothing.
/// </summary>
public static class Registrations {

  private static readonly bool registered;

  static Registrations() {
    Auditor.Auditor.RegisterOptions();
    BoogieOptionBag.RegisterOptions();
    CommonOptionBag.RegisterOptions();
    DafnyFile.RegisterOptions();
    DafnyMain.RegisterEmbeddedFiles();
    DafnyProject.RegisterOptions();
    DeveloperOptionBag.RegisterOptions();
    Function.RegisterOptions();
    GeneratorErrors.RegisterErrors();
    GenericErrors.RegisterErrors();
    GoBackend.RegisterOptions();
    IExecutableBackend.RegisterOptions();
    InternalDocstringRewritersPluginConfiguration.RegisterOptions();
    JavaBackend.RegisterOptions();
    MethodOrConstructor.RegisterOptions();
    MethodOrFunction.RegisterOptions();
    ModuleDefinition.RegisterOptions();
    ParseErrors.RegisterErrors();
    Printer.RegisterOptions();
    PrintStmt.RegisterOptions();
    PythonBackend.RegisterOptions();
    ResolutionErrors.RegisterErrors();
    RunAllTestsMainMethod.RegisterOptions();
    RustBackend.RegisterOptions();
    DafnyCore.Snippets.RegisterOptions();
    registered = true;
  }

  public static void Ensure() {
    Debug.Assert(registered, "A registry was read while registering, before everything was registered");
  }
}
