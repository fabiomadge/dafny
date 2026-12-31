using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dafny;

/// <summary>
/// Runs dafny commands one after the other in this process, so that they do not each pay for starting dafny.
/// docs/check-examples uses it for the documentation's examples.
/// The commands file holds, for each command, its working directory, the file for its standard output, the file
/// for its standard error and its arguments, each followed by a NUL character, and then one more NUL character, so
/// an argument cannot be empty. For each command, its exit code is written to the exit codes file, on a line of its
/// own. Both are usually named pipes; the processes that the commands start do not inherit them.
/// </summary>
static class BatchCommand {

  private static readonly Argument<FileInfo> CommandsArgument = new("commands") {
    Description = "The file to read the commands from"
  };

  private static readonly Argument<FileInfo> ExitCodesArgument = new("exit-codes") {
    Description = "The file to write the exit codes of the commands to"
  };

  public static Command Create() {
    var result = new Command("batch", "Run the dafny commands read from a file in this process, one after the other.") {
      Hidden = true
    };
    result.Add(CommandsArgument);
    result.Add(ExitCodesArgument);
    result.SetAction((parseResult, _) =>
      Run(parseResult.GetRequiredValue(CommandsArgument), parseResult.GetRequiredValue(ExitCodesArgument)));
    return result;
  }

  private static async Task<int> Run(FileInfo commandsFile, FileInfo exitCodesFile) {
    using var commands = new StreamReader(commandsFile.OpenRead(), Encoding.UTF8);
    await using var exitCodes = new StreamWriter(new FileStream(exitCodesFile.FullName, FileMode.Open, FileAccess.Write));
    var (consoleOutput, consoleError) = (Console.Out, Console.Error);
    while (ReadCommand(commands) is { } command) {
      int exitCode;
      await using (var outputWriter = new StreamWriter(command[1]))
      await using (var errorWriter = new StreamWriter(command[2])) {
        // What writes to the console rather than to the writers also goes to the command's files, as it would if
        // the command ran in a process of its own
        Console.SetOut(outputWriter);
        Console.SetError(errorWriter);
        try {
          Environment.CurrentDirectory = command[0];
          exitCode = await DafnyBackwardsCompatibleCli.MainWithWriters(outputWriter, errorWriter, TextReader.Null,
            command.Skip(3).ToArray());
        } catch (Exception e) {
          await errorWriter.WriteLineAsync($"Unhandled exception: {e}");
          // The exit code of a process that ends with an unhandled exception on Linux and macOS
          exitCode = 134;
        }
        finally {
          Console.SetOut(consoleOutput);
          Console.SetError(consoleError);
        }
      }
      await exitCodes.WriteLineAsync(exitCode.ToString());
      await exitCodes.FlushAsync();
    }
    return 0;
  }

  /// <summary>
  /// The fields of the next command, or null at the end of the input
  /// </summary>
  private static List<string>? ReadCommand(TextReader input) {
    var fields = new List<string>();
    var field = new StringBuilder();
    while (input.Read() is var c and not -1) {
      if (c != 0) {
        field.Append((char)c);
      } else if (field.Length == 0) {
        return fields;
      } else {
        fields.Add(field.ToString());
        field.Clear();
      }
    }
    return null;
  }
}
