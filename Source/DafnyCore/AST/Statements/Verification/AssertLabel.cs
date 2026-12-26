namespace DafnyLang;

public class AssertLabel : Label {

  [FilledInDuringTranslation]
  public Microsoft.Boogie.Expr? E;

  public AssertLabel(IOrigin tok, string name)
    : base(tok, name) {
  }
}