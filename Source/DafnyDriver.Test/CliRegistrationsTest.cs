using System.Reflection;
using Microsoft.Dafny;
using Microsoft.Dafny.LanguageServer;

namespace DafnyDriver.Test;

/// <summary>
/// What the CLI registers must not depend on which of its classes a process used first, so each test loads its own
/// copy of Dafny, in which none has been used yet.
/// </summary>
public class CliRegistrationsTest {

  [Fact]
  public async Task ACompilationReadsAProjectFileLibraryWithoutTheCommandLine() {
    var directory = Directory.CreateTempSubdirectory().FullName;
    var library = Path.Combine(directory, "library");
    Directory.CreateDirectory(library);
    await File.WriteAllTextAsync(Path.Combine(library, DafnyProject.FileName), "includes = [\"Library.dfy\"]");
    await File.WriteAllTextAsync(Path.Combine(library, "Library.dfy"), "module Library { function F(): int { 1 } }");
    var program = Path.Combine(directory, "Program.dfy");
    await File.WriteAllTextAsync(program, "module Program { import Library  const x := Library.F() }");

    var dafny = new FreshDafny();
    var output = new StringWriter();
    var options = dafny.Call(typeof(DafnyOptions), nameof(DafnyOptions.CreateUsingOldParser), output, null,
      new[] { "/compile:0", "/noVerify", $"/library:{Path.Combine(library, DafnyProject.FileName)}", program });
    var exitCode = await (Task<int>)dafny.Call(typeof(SynchronousCliCompilation), nameof(SynchronousCliCompilation.Run), options)!;
    Assert.True(exitCode == 0, output.ToString());
  }

  [Fact]
  public async Task UsingTheServerCommandFirstLeavesTheCommandLineWorking() {
    var dafny = new FreshDafny();
    var instance = dafny.Copy(typeof(ServerCommand)).GetMember(nameof(ServerCommand.Instance)).Single() switch {
      FieldInfo field => field.GetValue(null),
      PropertyInfo property => property.GetValue(null),
      _ => null
    };
    Assert.NotNull(instance);

    var output = new StringWriter();
    var exitCode = await (Task<int>)dafny.Call(typeof(DafnyNewCli), nameof(DafnyNewCli.Execute),
      TextReader.Null, output, output, new[] { "--version" })!;
    Assert.True(exitCode == 0, output.ToString());
  }
}
