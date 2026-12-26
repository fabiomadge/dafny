using System.Collections.Generic;
using System.Linq;
using Microsoft.Dafny.Auditor;

namespace Microsoft.Dafny;

public class OpaqueBlock : BlockStmt, ICanResolveNewAndOld, ICloneable<OpaqueBlock> {
  public List<AttributedExpression> Ensures;

  /**
   * Default is empty. Does not assume the method modifies as a default
   */
  public Specification<FrameExpression> Modifies;

  /// <summary>
  /// False for an opaque block written without a body. Without an ensures clause such a block compiles to nothing;
  /// with one, its ensures clauses are assumed, and it cannot be compiled.
  /// </summary>
  public bool HasBody { get; }

  protected OpaqueBlock(Cloner cloner, OpaqueBlock original) : base(cloner, original) {
    Ensures = original.Ensures.Select(cloner.CloneAttributedExpr).ToList();
    Modifies = cloner.CloneSpecFrameExpr(original.Modifies);
    HasBody = original.HasBody;
  }

  public override IEnumerable<Expression> SpecificationSubExpressions {
    get {
      foreach (var e in Ensures) {
        yield return e.E;
      }
      foreach (var e in Modifies.Expressions!) {
        yield return e.E;
      }
    }
  }

  [SyntaxConstructor]
  public OpaqueBlock(IOrigin origin, List<Statement> body,
    List<AttributedExpression> ensures,
    Specification<FrameExpression> modifies, List<Label> labels, Attributes? attributes = null, bool hasBody = true)
    : base(origin, body, labels, attributes) {
    Ensures = ensures;
    Modifies = modifies;
    HasBody = hasBody;
  }

  public override void GenResolve(INewOrOldResolver resolver, ResolutionContext resolutionContext) {
    if (!HasBody && !resolutionContext.IsGhost && resolver.Options.ForbidNondeterminism) {
      resolver.Reporter.Error(MessageSource.Resolver, GeneratorErrors.ErrorId.c_bodyless_opaque_block_forbidden, Origin,
        "opaque block without a body forbidden by the --enforce-determinism option");
    }

    resolver.Scope.PushMarker();
    foreach (Statement ss in Body) {
      resolver.ResolveStatementWithLabels(ss, resolutionContext);
    }
    resolver.Scope.PopMarker();

    resolver.ResolveAttributes(Modifies, resolutionContext);
    foreach (var fe in Modifies.Expressions!) {
      resolver.ResolveFrameExpression(fe, FrameExpressionUse.Modifies, resolutionContext);
    }

    foreach (var ensure in Ensures) {
      resolver.ResolveAttributes(ensure, resolutionContext);
      resolver.ResolveExpression(ensure.E, resolutionContext);
      resolver.ConstrainTypeExprBool(ensure.E, "Postcondition must be a boolean (got {0})");
    }
    base.GenResolve(resolver, resolutionContext);
  }

  public override void ResolveGhostness(ModuleResolver resolver, ErrorReporter reporter, bool mustBeErasable,
    ICodeContext codeContext, string? proofContext,
    bool allowAssumptionVariables, bool inConstructorInitializationPhase) {
    base.ResolveGhostness(resolver, reporter, mustBeErasable, codeContext, proofContext, allowAssumptionVariables,
      inConstructorInitializationPhase);
    // Unlike other blocks, an opaque block is not ghost because its statements are: like a call,
    // its effect on the code after it must not depend on its body.
    IsGhost = mustBeErasable;
  }

  /// <summary>
  /// True if the block compiles to nothing, because its statements are all ghost or it has none
  /// </summary>
  public bool CompilesToNothing => Body.All(s => s.IsGhost);

  /// <summary>
  /// The local variables that a block without a body may change: the mutable variables that its ensures clauses
  /// mention, as for a loop without a body.
  /// </summary>
  public List<IVariable> BodylessFrame(DafnyOptions options) {
    var freeVariables = new HashSet<IVariable>();
    var usesHeap = false;
    foreach (var ensure in Ensures) {
      FreeVariablesUtil.ComputeFreeVariables(options, ensure.E, freeVariables, ref usesHeap);
    }
    return freeVariables.Where(variable => variable.IsMutable).ToList();
  }

  public override IEnumerable<Assumption> Assumptions(Declaration decl) {
    if (!HasBody && Ensures.Count != 0) {
      yield return new Assumption(decl, Origin, AssumptionDescription.OpaqueBlockWithoutBody);
    }
  }

  public new OpaqueBlock Clone(Cloner cloner) {
    return new OpaqueBlock(cloner, this);
  }
}