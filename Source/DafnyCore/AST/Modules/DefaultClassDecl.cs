using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;

namespace Microsoft.Dafny;

public class DefaultClassDecl : TopLevelDeclWithMembers, RevealableTypeDecl {
  public override string WhatKind => "top-level module declaration";
  public override bool AcceptThis => false;

  public TopLevelDecl AsTopLevelDecl => this;
  private TypeDeclSynonymInfo? synonymInfo;

  /// <summary>
  /// The syntax deserializer builds a default class before it sets the class's module, which the synonym records, so
  /// the synonym is made when it is first needed.
  /// </summary>
  public TypeDeclSynonymInfo SynonymInfo {
    get => synonymInfo ??= new TypeDeclSynonymInfo(this);
    set => synonymInfo = value;
  }


  [SyntaxConstructor]
  public DefaultClassDecl(IOrigin origin, Name nameNode, Attributes? attributes,
    List<TypeParameter> typeArgs, ModuleDefinition enclosingModuleDefinition,
    List<MemberDecl> members, List<Type> traits)
    : base(origin, nameNode, enclosingModuleDefinition, typeArgs, members, attributes, traits) {
  }

  public DefaultClassDecl(ModuleDefinition enclosingModule, [Captured] List<MemberDecl> members)
    : base(SourceOrigin.NoToken, new Name("_default"), enclosingModule, [], members, null, []) {
    Contract.Requires(enclosingModule != null);
    Contract.Requires(Cce.NonNullElements(members));
    this.NewSelfSynonym();
  }
}