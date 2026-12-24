using System;
using System.Diagnostics.Contracts;
using JetBrains.Annotations;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;

namespace Microsoft.Dafny;

[ContractClassFor(typeof(IVariable))]
public abstract class IVariableContracts : NodeWithOrigin, IVariable {
  public string Name {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public string DafnyName {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public string DisplayName {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public string UniqueName {
    get {
      throw new NotImplementedException();
    }
  }
  public bool HasBeenAssignedUniqueName {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public string SanitizedName(CodeGenIdGenerator generator) {
    throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
  }

  public string CompileNameShadowable {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public string GetOrCreateCompileName(CodeGenIdGenerator generator) {
    throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
  }
  public Type Type {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public Type UnnormalizedType {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }
  public Type OptionalType {
    get {
      throw new NotImplementedException();  // this getter implementation is here only so that the Ensures contract can be given here
    }
  }

  public PreType? PreType { get; set; }

  public bool IsMutable {
    get {
      throw new NotImplementedException();
    }
  }
  public bool IsGhost {
    get {
      throw new NotImplementedException();
    }
  }
  public void MakeGhost() {
    throw new NotImplementedException();
  }
  public string AssignUniqueName(VerificationIdGenerator generator) {
    throw new NotImplementedException();
  }

  public abstract TokenRange NavigationRange { get; }
  public SymbolKind? Kind => throw new NotImplementedException();
  public string GetDescription(DafnyOptions options) {
    throw new NotImplementedException();
  }

  protected IVariableContracts(IOrigin origin) : base(origin) {
  }
}