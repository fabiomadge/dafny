#nullable disable
using System.IO;
using Microsoft.Boogie;
using VCGeneration;

namespace DafnyLang;

public class NullPrinter : OutputPrinter {
  public void ErrorWriteLine(TextWriter tw, string s) {
  }

  public void ErrorWriteLine(TextWriter tw, string format, params object[] args) {
  }

  public void AdvisoryWriteLine(TextWriter output, string format, params object[] args) {
  }

  public void Inform(string s, TextWriter tw) {
  }

  public void WriteTrailer(TextWriter textWriter, Microsoft.Boogie.PipelineStatistics stats) {
  }

  public void WriteErrorInformation(ErrorInformation errorInfo, TextWriter tw, bool skipExecutionTrace = true) {
  }

  public void ReportBplError(Microsoft.Boogie.IToken tok, string message, bool error, TextWriter tw, string category = null) {
  }

  public void ReportEndVerifyImplementation(Microsoft.Boogie.Implementation implementation, Microsoft.Boogie.ImplementationRunResult result) {
  }

  public Microsoft.Boogie.ExecutionEngineOptions Options { get; set; }
}