using Microsoft.Dafny;

namespace DafnyCore.Test;

public class OptionsAttributeTest {

  /// <summary>
  /// An option given twice takes its last value on the command line, and so must it in an {:options} attribute, which
  /// is parsed with the same options, whatever this process parsed before. DafnyCore's tests run no command line.
  /// </summary>
  [Fact]
  public async Task AnOptionsAttributeTakesTheLastValueOfARepeatedOption() {
    const string program = """
      module {:options "--function-syntax:4", "--function-syntax:3"} M {
        function method F(): int { 1 }
      }
      """;
    var options = DafnyOptions.CreateUsingOldParser(TextWriter.Null);
    var reporter = new BatchErrorReporter(options);
    await ProgramParser.Parse(program, new Uri("untitled:repeated"), reporter);
    Assert.True(reporter.ErrorCount == 0, string.Join("\n", reporter.AllMessages.Select(message => message.Message)));
  }
}
