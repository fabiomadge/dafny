#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DafnyCore;
using Microsoft.Boogie;
using VCGeneration;

namespace Microsoft.Dafny;

public static class ErrorReporterExtensions {
  public static void ReportBoogieError(this ErrorReporter reporter, ErrorInformation error,
    DafnyModel? counterexampleModel = null, bool useRange = true) {
    var usingSnippets = reporter.Options.Get(Snippets.ShowSnippets);
    var relatedInformation = new List<DafnyRelatedInformation>();
    foreach (var auxiliaryInformation in error.Aux) {
      if (auxiliaryInformation.Category == RelatedMessageCategory || auxiliaryInformation.Category == AssertedExprCategory) {
        error.Msg += "\n" + auxiliaryInformation.FullMsg;
      } else if (auxiliaryInformation.Category == RelatedLocationCategory) {
        var auxiliaryToken = BoogieGenerator.ToDafnyToken(auxiliaryInformation.Tok);
        relatedInformation.Add(new DafnyRelatedInformation(auxiliaryToken.ReportingRange, "", [auxiliaryInformation.Msg]));
        relatedInformation.AddRange(CreateDiagnosticRelatedInformationFor(auxiliaryToken, usingSnippets));
      } else {
        // The execution trace is an additional auxiliary which identifies itself with
        // line=0 and character=0. These positions cause errors when exposing them, Furthermore,
        // the execution trace message appears to not have any interesting information.
        if (auxiliaryInformation.Tok.line > 0) {
          reporter.Info(MessageSource.Verifier, BoogieGenerator.ToDafnyToken(auxiliaryInformation.Tok), auxiliaryInformation.Msg);
        }
      }
    }

    if (counterexampleModel != null) {
      error.Msg += "\n" + $"Related counterexample:\n{counterexampleModel}";
    }

    relatedInformation.AddRange(CreateDiagnosticRelatedInformationFor(BoogieGenerator.ToDafnyToken(error.Tok), usingSnippets));

    var dafnyToken = BoogieGenerator.ToDafnyToken(error.Tok);

    var diagnostic = new DafnyDiagnostic(MessageSource.Verifier, null!, dafnyToken.ReportingRange, [error.Msg],
      ErrorLevel.Error, relatedInformation);
    reporter.MessageCore(diagnostic);
  }

  private const string RelatedLocationCategory = "Related location";
  public const string RelatedMessageCategory = "Related message";

  /// <summary>
  /// What the solver reported, without what only makes sense next to the SMT-LIB input Boogie sent it: z3 starts an
  /// error with its position there and follows it with long listings, and an error reply comes as (error "...").
  /// </summary>
  public static IEnumerable<string> DescribeSolverErrors(IEnumerable<string> solverErrors) =>
    solverErrors.Select(error => {
      var line = error.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l != "") ?? error;
      line = Regex.Replace(line, "^\\(error \"(.*)\"\\)$", "$1");
      line = Regex.Replace(line, "^line \\d+ column \\d+: ", "");
      return "the solver reported: " + line;
    }).Distinct();

  /// <summary>
  /// The message with the errors the solver reported, as ReportBoogieError shows related messages.
  /// </summary>
  public static string WithSolverErrors(string message, IEnumerable<string> solverErrors) =>
    DescribeSolverErrors(solverErrors).Aggregate(message, (text, error) => text + "\n" + RelatedMessageCategory + ": " + error);

  /// <summary>
  /// The exception's message with the errors the solver reported during the check that failed.
  /// </summary>
  public static string WithSolverErrors(System.Exception exception) =>
    WithSolverErrors(exception.Message, (exception as UnexpectedProverOutputException)?.SolverErrors ?? []);
  public const string AssertedExprCategory = "Asserted expression";

  public static IEnumerable<DafnyRelatedInformation> CreateDiagnosticRelatedInformationFor(IOrigin token, bool usingSnippets) {
    var innerToken = token;
    while (innerToken is OriginWrapper wrapper) {
      if (innerToken is NestedOrigin nestedOrigin) {
        // Turning this on changes many regression tests, in a way that might be considered good,
        // but it should be turned on in a separate PR
        // There seem to be no LSP tests for this behavior, so turning it off did not affect those.

        // var dafnyToken = BoogieGenerator.ToDafnyToken(true, nestedOrigin.Outer);
        // if (!usingSnippets && dafnyToken.IncludesRange) {
        //   if (message == PostConditionFailingMessage) {
        //     var postcondition = dafnyToken.PrintOriginal();
        //     message = $"this postcondition could not be proved: {postcondition}";
        //   } else if (message == null|| message == RelatedLocationMessage*/) {
        //     message = $"Could not prove: {dafnyToken.PrintOriginal()}";
        //   }
        // }
        yield return new DafnyRelatedInformation(nestedOrigin.Inner.ReportingRange, "", [nestedOrigin.Message]);
        innerToken = nestedOrigin.Inner;
      } else {
        innerToken = wrapper.WrappedOrigin;
      }
    }
  }
}