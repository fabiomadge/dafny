#nullable disable
using System.Diagnostics.Contracts;

namespace DafnyLang;

class ResolverBottomUpVisitor : BottomUpVisitor {
  protected ModuleResolver resolver;
  public ResolverBottomUpVisitor(ModuleResolver resolver) {
    Contract.Requires(resolver != null);
    this.resolver = resolver;
  }
}