using DafnyLang;
using DafnyLang.Plugins;

public class RewriterAllowingVerification : Rewriter {
  public RewriterAllowingVerification(ErrorReporter reporter) : base(reporter) { }

  public override void PostResolve(Program program) {
    Reporter.Error(MessageSource.Compiler, program.GetStartOfFirstFileToken(), "Verification may proceed");
  }
}