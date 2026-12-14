using Microsoft.Dafny.LanguageServer.Language;
using Microsoft.Dafny.LanguageServer.Language.Symbols;
using Microsoft.Dafny.LanguageServer.Workspace;

namespace Microsoft.Dafny.LanguageServer;

/// <summary>
/// Registers the language server's options with Dafny's registries, once, after DafnyCore's. Whatever hosts the server
/// calls Ensure before it binds them: configuring options for the server and starting it do.
/// </summary>
public static class LanguageServerRegistrations {

  static LanguageServerRegistrations() {
    Registrations.Ensure();
    DafnyOptions.RegisterLegacyBinding(LanguageServer.VerifySnapshots, (options, u) => options.VerifySnapshots = (int)u);

    OptionRegistry.RegisterOption(ProjectManager.Verification, OptionScope.Cli);
    OptionRegistry.RegisterOption(GhostStateDiagnosticCollector.GhostIndicators, OptionScope.Cli);
    OptionRegistry.RegisterOption(GutterIconAndHoverVerificationDetailsManager.LineVerificationStatus, OptionScope.Cli);
    OptionRegistry.RegisterOption(LanguageServer.VerifySnapshots, OptionScope.Cli);
    OptionRegistry.RegisterOption(DafnyLangSymbolResolver.UseCaching, OptionScope.Cli);
    OptionRegistry.RegisterOption(ProjectManager.UpdateThrottling, OptionScope.Cli);
    OptionRegistry.RegisterOption(ProjectManager.ReuseSolvers, OptionScope.Cli);
    OptionRegistry.RegisterOption(LegacySignatureAndCompletionTable.MigrateSignatureAndCompletionTable, OptionScope.Cli);
    OptionRegistry.RegisterOption(CachingProjectFileOpener.ProjectFileCacheExpiry, OptionScope.Cli);
  }

  public static void Ensure() {
  }
}
