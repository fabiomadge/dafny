using System.CommandLine;
using System.Linq;

namespace Microsoft.Dafny.LanguageServer;

public class ServerCommand {
  /// <summary>
  /// The server command of the Dafny CLI, which DafnyNewCli creates with the other commands.
  /// </summary>
  public static Command Instance => DafnyNewCli.RootCommand.Subcommands.Single(command => command.Name == "server");

  private ServerCommand() {
  }

  internal static Command Create() {
    var result = new Command("server", "Start the Dafny language server");
    foreach (var option in LanguageServer.Options) {
      result.Add(option);
    }
    DafnyNewCli.SetHandlerUsingDafnyOptionsContinuation(result, async (options, context) => {
      options.Set(DafnyFile.DoNotVerifyDependencies, true);
      LanguageServer.ConfigureDafnyOptionsForServer(options);
      await LanguageServer.Start(options);
      return 0;
    });
    return result;
  }

}
