#nullable disable
using System.Diagnostics.Contracts;

namespace Dafny;

class ResolverBottomUpVisitor : BottomUpVisitor {
  protected ModuleResolver resolver;
  public ResolverBottomUpVisitor(ModuleResolver resolver) {
    Contract.Requires(resolver != null);
    this.resolver = resolver;
  }
}