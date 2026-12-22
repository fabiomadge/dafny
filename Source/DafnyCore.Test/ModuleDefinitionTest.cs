using Microsoft.Dafny;

namespace DafnyCore.Test;

public class ModuleDefinitionTest {
  [Fact]
  public void AnExportSetGetsTheSignatureOfTheModuleThatAdoptsIt() {
    var options = DafnyOptions.CreateUsingOldParser(TextWriter.Null);
    var exportSet = new ModuleExportDecl(options, Token.NoToken, new Name("E"), null, null, [], [],
      false, false, false, false);
    var module = new ModuleDefinition(Token.NoToken, new Name("A"), [], ModuleKindEnum.Abstract, null, null, null,
      null, [exportSet], []);
    Assert.Same(module, exportSet.EnclosingModuleDefinition);
    Assert.Same(module, exportSet.Signature.ModuleDef);
    Assert.True(exportSet.Signature.IsAbstract);
  }
}
