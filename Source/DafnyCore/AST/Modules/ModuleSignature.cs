using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Microsoft.Dafny;

public class ModuleSignature {
  // Null until resolution registers the signature, and for the empty signature that error recovery makes. Left
  // oblivious because declaring it nullable would flag many readers that run after resolution.
#nullable disable
  public VisibilityScope VisibilityScope = null;
#nullable restore
  public Dictionary<string, ModuleDecl> ShadowedImportedModules = new();
  public Dictionary<string, TopLevelDecl> TopLevels = new();
  public Dictionary<string, ModuleExportDecl> ExportSets = new();
  public Dictionary<string, Tuple<DatatypeCtor, bool>> Ctors = new();
  public Dictionary<string, MemberDecl> StaticMembers = new();
  // Null if this signature does not correspond to a specific definition, such as the empty signature that error
  // recovery makes. Left oblivious because declaring it nullable would flag many readers that run after resolution.
#nullable disable
  public ModuleDefinition ModuleDef = null;
#nullable restore
  public ModuleSignature? Refines = null;
  public bool IsAbstract = false;
  public ModuleSignature() { }
  public int? ResolvedHash { get; set; }

  // Qualified accesses follow module imports
  public bool FindImport(string name, [NotNullWhen(true)] out ModuleDecl? decl) {
    if (TopLevels.TryGetValue(name, out var top) && top is ModuleDecl) {
      decl = (ModuleDecl)top;
      return true;
    } else {
      decl = null;
      return false;
    }
  }
}