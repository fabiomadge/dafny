#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;

namespace Dafny.Triggers;

/// <summary>
/// Determines the triggers for a comprehension that resulted from splitting another one
/// </summary>
class SplitPartTriggerWriter {
  public ComprehensionExpr Comprehension { get; set; }
  public List<TriggerTerm> CandidateTerms { get; set; }
  public List<TriggerCandidate> Candidates { get; set; }
  private List<TriggerCandidate> RejectedCandidates { get; }
  public List<Tuple<Expression, IdentifierExpr>> NamedExpressions { get; }
  // Whether the matching-loop rewrite found a term to name, even one that it could not name
  internal bool NeedsNames { get; private set; }
  private List<TriggerMatch> loopingMatches;

  private bool AllowsLoops {
    get {
      Contract.Requires(!(Comprehension is QuantifierExpr) || ((QuantifierExpr)Comprehension).SplitQuantifier == null); // Don't call this on a quantifier with a Split clause: it's not a real quantifier
      // This is different from nowarn: it won't remove loops at all, even if another trigger is available.
      return Attributes.Contains(Comprehension.Attributes, "matchingloop");
    }
  }

  private bool CouldSuppressLoops { get; set; }

  // The free variables, outside statements, of the comprehension that this part comes from
  private readonly ISet<IVariable> outerVariables;

  internal SplitPartTriggerWriter(ComprehensionExpr comprehension, ISet<IVariable> outerVariables) {
    this.Comprehension = comprehension;
    this.outerVariables = outerVariables;
    this.RejectedCandidates = [];
    this.NamedExpressions = [];
  }

  // Variables in scope throughout this part, including all that its triggers can use
  private HashSet<IVariable> VariablesInScope() => [.. outerVariables, .. Comprehension.BoundVars];

  internal void TrimInvalidTriggers() {
    Contract.Requires(CandidateTerms != null);
    Contract.Requires(Candidates != null);
    var inScope = VariablesInScope();
    Candidates = Candidates.Where(tr => tr.MentionsAll(Comprehension.BoundVars) &&
      tr.Terms.All(term => term.Variables.IsSubsetOf(inScope))).ToList();
  }

  public bool DetectAndFilterLoopingCandidates(ErrorReporter reporter) {
    var looping = new List<TriggerCandidate>();
    var loopingMatches = new List<TriggerMatch>();

    var nonLoopingCandidates = new List<TriggerCandidate>();
    foreach (var candidate in Candidates) {
      var loopingSubterms = candidate.LoopingSubterms(Comprehension, reporter.Options).ToList();
      if (loopingSubterms.Any()) {
        looping.Add(candidate);
        loopingMatches = loopingSubterms.ToList();
        candidate.Annotation = "may loop with " + string.Join(", ",
          loopingSubterms.Select(t => "\"" + Printer.ExprToString(reporter.Options, t.OriginalExpr) + "\""));
      } else {
        nonLoopingCandidates.Add(candidate);
      }
    }

    CouldSuppressLoops = nonLoopingCandidates.Count > 0;
    this.loopingMatches = loopingMatches;
    if (!AllowsLoops && CouldSuppressLoops) {
      Candidates = nonLoopingCandidates;
      RejectedCandidates.AddRange(looping);
    }

    return looping.Count > 0;
  }

  public bool RewriteMatchingLoop(ErrorReporter reporter, ModuleDefinition module) {
    if (!NeedsAutoTriggers() || !WantsMatchingLoopRewrite()) {
      return false;
    }

    var triggersCollector = new TriggersCollector(new(),
      reporter.Options, module);
    // rewrite quantifier to avoid matching loops
    // before:
    //    assert forall i :: 0 <= i < a.Length-1 ==> a[i] <= a[i+1];
    // after, in the verifier's translation:
    //    assert forall i,j {:trigger a[i], a[j]} :: j == i+1 ==> 0 <= i < a.Length-1 ==> a[i] <= a[j];
    // The verifier binds a name in its translation of the part, so its term can use only the variables in scope there
    var inScope = VariablesInScope();
    var substMap = new List<Tuple<Expression, IdentifierExpr>>();
    foreach (var triggerMatch in loopingMatches) {
      var e = triggerMatch.OriginalExpr;
      if (triggersCollector.IsPotentialTriggerCandidate(e) && triggersCollector.IsTriggerKiller(e)) {
        foreach (var sub in e.SubExpressions) {
          if (triggersCollector.IsTriggerKiller(sub) && (!triggersCollector.IsPotentialTriggerCandidate(sub))) {
            NeedsNames = true;
            if (!FreeVariablesUtil.ComputeFreeVariables(reporter.Options, sub).IsSubsetOf(inScope)) {
              continue;
            }
            var entry = substMap.Find(x => ExprExtensions.ExpressionEq(sub, x.Item1));
            if (entry == null) {
              var newBv = new BoundVar(sub.Origin, "_t#" + substMap.Count, sub.Type);
              var ie = new IdentifierExpr(sub.Origin, newBv.Name) { Var = newBv, Type = newBv.Type };
              substMap.Add(new Tuple<Expression, IdentifierExpr>(sub, ie));
            }
          }
        }
      }
    }

    var quantifier = (QuantifierExpr)Comprehension;
    var s = new NamedTermSubstituter(substMap, reporter.Options);
    var range = quantifier.Range == null ? null : s.Substitute(quantifier.Range);
    var term = s.Substitute(quantifier.Term);
    var used = substMap.FindAll(x => s.Used.Contains(x.Item2));
    if (used.Count != 0) {
      NamedExpressions.AddRange(used);
      Comprehension = Bind(quantifier, range, term, used);
    }
    Candidates.Clear();
    CandidateTerms.Clear();
    loopingMatches.Clear();
    RejectedCandidates.Clear();
    return true;

    // don't rewrite the quantifier if we are not auto generate triggers.
    // This is because rewriting introduces new boundvars and will cause
    // user provided triggers not mention all boundvars
  }

  /// <summary>
  /// A copy of the quantifier with the range and term given that also binds each name's variable to its term, as the
  /// verifier's translation does, which keeps the term's own subterms as candidates
  /// </summary>
  private static QuantifierExpr Bind(QuantifierExpr quantifier, Expression range, Expression term,
    List<Tuple<Expression, IdentifierExpr>> names) {
    foreach (var (named, variable) in names) {
      var definition = new BinaryExpr(quantifier.Origin, BinaryExpr.ResolvedOpcode.EqCommon, variable, named);
      range = range == null ? definition : new BinaryExpr(quantifier.Origin, BinaryExpr.ResolvedOpcode.And, definition, range);
    }
    var boundVars = quantifier.BoundVars.Concat(names.Select(x => (BoundVar)x.Item2.Var)).ToList();
    var attributes = TriggerUtils.CopyAttributes(quantifier.Attributes);
    return quantifier is ForallExpr
      ? new ForallExpr(quantifier.Origin, boundVars, range, term, attributes) { Type = quantifier.Type }
      : new ExistsExpr(quantifier.Origin, boundVars, range, term, attributes) { Type = quantifier.Type };
  }

  /// <summary>
  /// Replaces each term with its variable. A term that reads the heap is not replaced inside an "old" or a lambda, where
  /// it reads another heap and the verifier does not replace it either.
  /// </summary>
  private class NamedTermSubstituter : Substituter {
    private readonly List<(Expression Term, IdentifierExpr Variable, bool ReadsHeap)> terms = [];
    private bool otherHeap;
    public readonly HashSet<IdentifierExpr> Used = [];

    public NamedTermSubstituter(List<Tuple<Expression, IdentifierExpr>> substMap, DafnyOptions options)
      : base(null, new Dictionary<IVariable, Expression>(), new Dictionary<TypeParameter, Type>()) {
      foreach (var (term, variable) in substMap) {
        var readsHeap = false;
        FreeVariablesUtil.ComputeFreeVariables(options, term, new HashSet<IVariable>(), ref readsHeap);
        terms.Add((term, variable, readsHeap));
      }
    }

    public override Expression Substitute(Expression expr) {
      foreach (var (term, variable, readsHeap) in terms) {
        if (!(readsHeap && otherHeap) && ExprExtensions.ExpressionEq(expr, term)) {
          Used.Add(variable);
          return variable;
        }
      }
      if (expr is not (OldExpr or LambdaExpr)) {
        return base.Substitute(expr);
      }
      var outer = otherHeap;
      otherHeap = true;
      var result = base.Substitute(expr);
      otherHeap = outer;
      return result;
    }
  }

  // TODO Check whether this makes verification faster
  public void FilterStrongCandidates() {
    var newCandidates = new List<TriggerCandidate>();
    foreach (var candidate in Candidates) {
      var weakerCandidates = Candidates.Where(candidate.IsStrongerThan).ToList();
      if (weakerCandidates.Any()) {
        RejectedCandidates.Add(candidate);
        candidate.Annotation = "more specific than " + string.Join(", ", weakerCandidates);
      } else {
        newCandidates.Add(candidate);
      }
    }
    Candidates = newCandidates;
  }

  public void CommitTrigger(ErrorReporter errorReporter, int? splitPartIndex, SystemModuleManager systemModuleManager) {
    bool suppressWarnings = Attributes.Contains(Comprehension.Attributes, "nowarn");
    var reportingToken = Comprehension.Origin;
    var warningLevel = suppressWarnings ? ErrorLevel.Info : ErrorLevel.Warning;

    if (!WantsAutoTriggers()) {
      // NOTE: split and autotriggers attributes are passed down to Boogie
      errorReporter.Message(MessageSource.Rewriter, ErrorLevel.Info, null, reportingToken,
        "The attribute {:autotriggers false} may cause brittle verification. " +
        "It's better to remove this attribute, or as a second option, manually define a trigger using {:trigger}. " +
        "For more information, see the section on quantifier instantiation rules in the reference manual.");
    }

    if (!NeedsAutoTriggers()) {
      return;
    }

    AddTriggerAttribute(systemModuleManager);

    if (Attributes.Contains(Comprehension.Attributes, "auto_generated")) {
      return;
    }

    string InfoFirstLineEnd(int count) {
      return count < 2 ? " " : "\n  ";
    }

    var messages = new List<string>();
    if (splitPartIndex != null) {
      messages.Add($"Part #{splitPartIndex} is '{Comprehension.Term}'");
    }
    if (Candidates.Any()) {
      var subst = Util.Comma("", NamedExpressions, pair => $" where {pair.Item2} := {pair.Item1}");
      messages.Add($"Selected triggers:{InfoFirstLineEnd(Candidates.Count)}{string.Join(", ", Candidates)}{subst}");
    }
    if (RejectedCandidates.Any()) {
      messages.Add($"Rejected triggers:{InfoFirstLineEnd(RejectedCandidates.Count)}{string.Join("\n  ", RejectedCandidates)}");
    }

    if (messages.Any()) {
      errorReporter.Message(MessageSource.Rewriter, ErrorLevel.Info, null, reportingToken, string.Join("\n", messages));
    }

    const string hint = "To silence this warning, add an explicit trigger using the {:trigger} attribute. " +
                        "For more information, see the section on quantifier instantiation rules in the reference manual.";
    if (!CandidateTerms.Any() || !Candidates.Any()) {
      if (Attributes.Contains(Comprehension.Attributes, "_delayTriggerWarning")) {
        // Just record the fact that no auto-trigger was found
        Comprehension.Attributes = new Attributes("_noAutoTriggerFound", new List<Expression>(), Comprehension.Attributes);
      } else {
        errorReporter.Message(MessageSource.Rewriter, warningLevel, null, reportingToken,
          "Could not find a trigger for this quantifier. Without a trigger, the quantifier may cause brittle verification. " + hint);
      }
    } else if (!CouldSuppressLoops && !AllowsLoops) {
      errorReporter.Message(MessageSource.Rewriter, warningLevel, null, reportingToken,
        "Triggers were added to this quantifier that may introduce matching loops, which may cause brittle verification. " + hint);
    }
  }

  public static void DisableEmptyTriggers(Attributes attribs, String attrName) {
    foreach (var attr in attribs.AsEnumerable()) {
      if (attr.Name == attrName && attr.Args.Count == 0) {
        // Remove an empty trigger attribute, so it does not crash Boogie,
        // and effectively becomes a way to silence a Dafny warning
        attr.Name = $"deleted-{attrName}";
      }
    }
  }

  private void AddTriggerAttribute(SystemModuleManager systemModuleManager) {
    // A trigger has each named term where the copy has its variable. Only a translation that binds a variable to each
    // term can use such a trigger, so it is internal, as the terms are
    var terms = new Substituter(null, NamedExpressions.ToDictionary(x => x.Item2.Var, x => x.Item1),
      new Dictionary<TypeParameter, Type>());
    foreach (var candidate in Candidates) {
      Comprehension.Attributes = new Attributes(NamedExpressions.Count == 0 ? "trigger" : "_trigger",
        candidate.Terms.ConvertAll(t => Expression.WrapAsParsedStructureIfNecessary(
          NamedExpressions.Count == 0 ? t.Expr : terms.Substitute(t.Expr), systemModuleManager)),
        Comprehension.Attributes);
    }
    if (Candidates.Count != 0 && NamedExpressions.Count != 0) {
      Comprehension.Attributes = new Attributes("_named", NamedExpressions.ConvertAll(x => x.Item1), Comprehension.Attributes);
    }
  }

  private bool WantsAutoTriggers() {
    bool wantsAutoTriggers = true;
    return !Attributes.ContainsBool(Comprehension.Attributes, "autotriggers", ref wantsAutoTriggers) || wantsAutoTriggers;
  }

  private bool NeedsAutoTriggers() {
    return !Attributes.Contains(Comprehension.Attributes, "trigger") && !Attributes.Contains(Comprehension.Attributes, "_trigger") &&
           WantsAutoTriggers();
  }

  bool WantsMatchingLoopRewrite() {
    bool wantsMatchingLoopRewrite = true;
    return (!Attributes.ContainsBool(Comprehension.Attributes, "matchinglooprewrite", ref wantsMatchingLoopRewrite) || wantsMatchingLoopRewrite) && WantsAutoTriggers();
  }
}