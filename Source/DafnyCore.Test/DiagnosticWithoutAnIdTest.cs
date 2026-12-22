using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DiagnosticWithoutAnIdTest {
  [Fact]
  public void TheLanguageServerGivesItNoCode() {
    var range = new Token(1, 1) { Uri = new Uri("file:///m.dfy") }.ReportingRange;
    var diagnostic = new DafnyDiagnostic(MessageSource.Verifier, null, range, ["a postcondition could not be proved"],
      ErrorLevel.Error, []);
    Assert.Null(diagnostic.ToLspDiagnostic().Code);
  }
}
