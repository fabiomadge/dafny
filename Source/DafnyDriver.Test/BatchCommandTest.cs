using System.Diagnostics;
using System.Reflection;

namespace DafnyDriver.Test;

public class BatchCommandTest {

  [Fact]
  public async Task RunsEachCommandInItsDirectoryWithItsOwnOutputAndExitCode() {
    var directory = Directory.CreateTempSubdirectory().FullName;
    await File.WriteAllTextAsync(Path.Combine(directory, "correct.dfy"), "method M() ensures true {}");
    await File.WriteAllTextAsync(Path.Combine(directory, "wrong.dfy"), "method M() { var x: int := true; }");
    string Output(int i) => Path.Combine(directory, $"{i}.out");
    string Error(int i) => Path.Combine(directory, $"{i}.err");
    string Command(int i, params string[] arguments) =>
      string.Concat(new[] { directory, Output(i), Error(i) }.Concat(arguments).Select(field => field + '\0')) + '\0';
    var commands = Path.Combine(directory, "commands");
    var exitCodes = Path.Combine(directory, "exit-codes");
    // The programs are named relative to the working directory of the commands
    await File.WriteAllTextAsync(commands,
      Command(0, "resolve", "correct.dfy") + Command(1, "resolve", "--use-basename-for-filename", "wrong.dfy"));
    await File.WriteAllTextAsync(exitCodes, "");

    // In a process of its own, since the commands change the working directory and the console of their process
    var processInfo = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    processInfo.ArgumentList.Add(Path.Join(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "DafnyDriver.dll"));
    foreach (var argument in new[] { "batch", commands, exitCodes }) {
      processInfo.ArgumentList.Add(argument);
    }
    using var process = Process.Start(processInfo)!;
    await process.WaitForExitAsync();

    Assert.Equal(0, process.ExitCode);
    Assert.Equal(new[] { "0", "2" }, await File.ReadAllLinesAsync(exitCodes));
    Assert.Contains("Dafny program verifier did not attempt verification", await File.ReadAllTextAsync(Output(0)));
    Assert.Contains("wrong.dfy(1,27): Error: boolean literal used as if it had type int", await File.ReadAllTextAsync(Output(1)));
    Assert.Equal("", await File.ReadAllTextAsync(Error(1)));
    Directory.Delete(directory, true);
  }
}
