using Microsoft.Dafny;

namespace DafnyCore.Test;

public class BuiltinAtAttributesTest {
  /// @Compile's omitted argument defaults to true. Each program needs its own copy of that default: resolution
  /// fills in the copy it puts into the program.
  [Fact]
  public async Task ProgramsDoNotShareADefaultArgument() {
    var first = await CompileArgument();
    var second = await CompileArgument();
    Assert.NotSame(first, second);
    Assert.All(Attributes.BuiltinAtAttributes.SelectMany(attribute => attribute.Args),
      argument => Assert.Null(argument.DefaultValue?.PreType));
  }

  private static async Task<Expression> CompileArgument() {
    var options = DafnyOptions.CreateUsingOldParser(TextWriter.Null);
    var reporter = new BatchErrorReporter(options);
    Microsoft.Dafny.Type.ResetScopes();
    var parse = await ProgramParser.Parse("@Compile method M() { }", new Uri("untitled:compile.dfy"), reporter);
    await new ProgramResolver(parse.Program).Resolve(CancellationToken.None);
    Assert.Equal(0, reporter.ErrorCount);
    var method = parse.Program.DefaultModuleDef.DefaultClass!.Members.Single(member => member.Name == "M");
    return Attributes.Find(method.Attributes, "compile")!.Args.Single();
  }
}
