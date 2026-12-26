using System.Collections.Generic;
using DafnyLang.LanguageServer.Workspace.Notifications;
using OmniSharp.Extensions.LanguageServer.Protocol;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;

namespace DafnyLang.LanguageServer.Plugins;

public interface IDafnyCodeActionInput {
  /// <summary>
  /// The URI of the document being considered
  /// </summary>
  DocumentUri Uri { get; }
  Node? Program { get; }
  IEnumerable<FileDiagnostic> Diagnostics { get; }
  VerificationTree? VerificationTree { get; }
}