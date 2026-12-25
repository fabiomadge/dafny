using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Microsoft.Dafny;

public class ModuleSignature {
  // Left oblivious because most of its many readers run after resolution has set it.
#nullable disable
  public VisibilityScope VisibilityScope = null;
#nullable restore
  public Dictionary<string, ModuleDecl> ShadowedImportedModules = new();
  public Dictionary<string, TopLevelDecl> TopLevels = new();
  public Dictionary<string, ModuleExportDecl> ExportSets = new();
  public Dictionary<string, Tuple<DatatypeCtor, bool>> Ctors = new();
  public Dictionary<string, MemberDecl> StaticMembers = new();
  public ModuleDefinition? ModuleDef = null; // Note: this is null if this signature does not correspond to a specific definition (i.e.
  // it is abstract). Otherwise, it points to that definition.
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