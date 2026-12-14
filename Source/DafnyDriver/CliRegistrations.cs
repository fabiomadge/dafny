using Microsoft.Dafny.LanguageServer;

namespace Microsoft.Dafny;

/// <summary>
/// Registers what the Dafny CLI adds to Dafny's registries, once, after DafnyCore and the language server registered
/// theirs: its commands' options, and the handler that reads a project file given as a library. Building the command
/// line calls Ensure, and so do the compilations that can run without it.
/// </summary>
static class CliRegistrations {

  static CliRegistrations() {
    LanguageServerRegistrations.Ensure();
    DafnyFile.RegisterExtensionHandler(DafnyProject.Extension, (options, fileSystem, reporter, uri, uriOrigin, asLibrary) =>
      DafnyNewCli.HandleDafnyProject(fileSystem, options, reporter, uri, uriOrigin, asLibrary));
    CoverageReportCommand.RegisterOptions();
    DocCommand.RegisterOptions();
    FormatCommand.RegisterOptions();
    GenerateTestsCommand.RegisterOptions();
    MeasureComplexityCommand.RegisterOptions();
    RunCommand.RegisterOptions();
    TestCommand.RegisterOptions();
    VerifyCommand.RegisterOptions();
  }

  public static void Ensure() {
  }
}
