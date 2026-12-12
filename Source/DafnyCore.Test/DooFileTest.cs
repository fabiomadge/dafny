using DafnyCore.Generic;
using Microsoft.Dafny;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tomlyn;

namespace DafnyCore.Test;

public class DooFileTest {
  [Fact]
  public async Task RoundTripCurrentVersion() {
    var options = DafnyOptions.Default;
    options.ApplyDefaultOptionsWithoutSettingsDefault();
    var program = await ParseProgram("module MyModule { function TheAnswer(): int { 42 } }", options);
    options.ProcessSolverOptions(program.Reporter, Token.Cli);
    var dooFile = new DooFile(program);

    var path = Path.GetTempFileName();
    dooFile.Write(path);
    var loadedDooFile = await DooFile.Read(path);

    Assert.Equal(DooFile.ManifestData.CurrentDooFileVersion, loadedDooFile.Manifest.DooFileVersion);
    Assert.Equal(options.VersionNumber, loadedDooFile.Manifest.DafnyVersion);
    Assert.Equal(options.SolverIdentifier, loadedDooFile.Manifest.SolverIdentifier);
    Assert.Equal(options.SolverVersion.ToString(), loadedDooFile.Manifest.SolverVersion);
  }

  [Fact]
  public void UnknownManifestEntries() {
    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "TestFiles/DooFileTest/badManifest.toml");
    var source = File.ReadAllText(filePath);
    Assert.Throws<TomlException>(() => DooFile.ManifestData.Read(new StringReader(source)));
  }

  [Fact]
  public void ManifestLeavesOutAnEmptyList() {
    var options = DafnyOptions.CreateUsingOldParser(TextWriter.Null);
    options.Set(BoogieOptionBag.BoogieArguments, Array.Empty<string>());
    var manifest = WriteManifest(new DooFile.ManifestData(options));
    Assert.DoesNotContain("boogie", manifest);
  }

  [Fact]
  public void ManifestWritesAListAfterTheOtherOptions() {
    var options = DafnyOptions.CreateUsingOldParser(TextWriter.Null);
    options.Set(BoogieOptionBag.BoogieArguments, new[] { "/vcsCores:2", "/trace" });
    var lines = WriteManifest(new DooFile.ManifestData(options)).TrimEnd('\n').Split('\n');
    Assert.Equal("boogie = [\"/vcsCores:2\", \"/trace\"]", lines[^1]);
  }

  // Other Dafny releases read this text, and Scripts/bump_version_number.js edits the checked-in manifests in place.
  [Fact]
  public void ManifestFormat() {
    var manifest = new DooFile.ManifestData {
      DooFileVersion = "1.0",
      DafnyVersion = "4.11.1.0",
      SolverIdentifier = "Z3",
      SolverVersion = "4.16.0",
      Options = TomlUtil.RecordedOptions(new Dictionary<string, object?> {
        { "allow-warnings", false },
        { "boogie", new[] { "/vcsCores:2", "\"quoted\" \\ é" } },
        { "default-function-opacity", CommonOptionBag.DefaultFunctionOpacityOptions.Opaque },
        { "function-syntax", "4" },
        { "library", Array.Empty<string>() },
        { "solver-path", null },
        { "unicode-char", true },
      })
    };
    Assert.Equal("""
      doo_file_version = "1.0"
      dafny_version = "4.11.1.0"
      solver_identifier = "Z3"
      solver_version = "4.16.0"
      [options]
      allow-warnings = false
      default-function-opacity = "Opaque"
      function-syntax = "4"
      unicode-char = true
      boogie = ["/vcsCores:2", "\"quoted\" \\ é"]

      """.ReplaceLineEndings("\n"), WriteManifest(manifest));
  }

  private static string WriteManifest(DooFile.ManifestData manifest) {
    var writer = new StringWriter();
    manifest.Write(writer);
    return writer.ToString();
  }

  private static async Task<Program> ParseProgram(string dafnyProgramText, DafnyOptions options) {
    const string fullFilePath = "untitled:foo";
    var rootUri = new Uri(fullFilePath);
    Microsoft.Dafny.Type.ResetScopes();
    var errorReporter = new ConsoleErrorReporter(options);
    var parseResult = await ProgramParser.Parse(dafnyProgramText, rootUri, errorReporter);
    Assert.Equal(0, errorReporter.ErrorCount);
    return parseResult.Program;
  }
}
