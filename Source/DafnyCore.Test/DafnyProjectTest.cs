using Microsoft.Dafny;

namespace DafnyCore.Test;

public class DafnyProjectTest {
  [Fact]
  public void Equality() {
    var randomFileName = Path.GetTempFileName();
    var first = new DafnyProject(null, new Uri(randomFileName, UriKind.Absolute), null,
      new[] { "a", "a2" }.ToHashSet(),
      new[] { "b", "b2" }.ToHashSet(), new Dictionary<string, object>() {
        { "c", "d" },
        { "e", "f" }
      }
    );

    var second = new DafnyProject(null, new Uri(randomFileName, UriKind.Absolute), null,
      new[] { "a2", "a" }.ToHashSet(),
      new[] { "b2", "b" }.ToHashSet(),
      new Dictionary<string, object>() {
        { "e", "f" },
        { "c", "d" },
      }
    );

    Assert.Equal(first, second);

    first.Options.Add("k", "1, 2, 3");
    second.Options.Add("k", "1, 2, 3");

    Assert.Equal(first, second);

    first.Options.Add("m", "1, 2, 3");
    second.Options.Add("m", "3, 2, 1");
    Assert.NotEqual(first, second);
  }

  [Theory]
  // The user guide's example gave `base` an array, which crashed Dafny.
  [InlineData("base = [\"common.dfyconfig.toml\"]", 1, 8)]
  // TOML does not allow a key to be defined twice.
  [InlineData("includes = [\"a.dfy\"]\nincludes = [\"b.dfy\"]", 2, 1)]
  [InlineData("# a comment\n\nincludess = [\"a.dfy\"]", 3, 1)]
  public async Task MalformedProjectFileGivesAnErrorAtItsPosition(string text, int line, int column) {
    var directory = Path.Combine(Path.GetTempPath(), "dafny-project-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try {
      var path = Path.Combine(directory, DafnyProject.FileName);
      await File.WriteAllTextAsync(path, text);
      var project = await DafnyProject.Open(OnDiskFileSystem.Instance, new Uri(path), Token.Cli);
      var error = Assert.Single(project.Errors.AllMessagesByLevel[ErrorLevel.Error]);
      Assert.Equal((line, column), (error.Range.StartToken.line, error.Range.StartToken.col));
    }
    finally {
      Directory.Delete(directory, true);
    }
  }

  // Regression test for https://github.com/dafny-lang/dafny/issues/6476: an include like `file.dfy` must not
  // also match `File.dfy`. The strict check only applies where it's both relevant and constructible -- a
  // case-sensitive OS whose filesystem actually distinguishes the two files (e.g. a typical Linux runner).
  [Fact]
  public void IncludeMatchingDoesNotMatchOtherCasingsOnCaseSensitiveOs() {
    var directory = Path.Combine(Path.GetTempPath(), "dafny-6476-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try {
      File.WriteAllText(Path.Combine(directory, "file.dfy"), "");
      // On a case-insensitive filesystem this overwrites file.dfy (one file remains); on a case-sensitive
      // one it creates a distinct second file.
      File.WriteAllText(Path.Combine(directory, "File.dfy"), "");
      var distinctFilesExist = Directory.GetFiles(directory, "*.dfy").Length == 2;

      var projectUri = new Uri(Path.Combine(directory, DafnyProject.FileName));
      var project = new DafnyProject(null, projectUri, null, new HashSet<string> { "file.dfy" });

      var matched = project.GetRootSourceUris(OnDiskFileSystem.Instance)
        .Select(uri => Path.GetFileName(uri.LocalPath)).ToHashSet();

      var caseSensitiveOs = DafnyProject.FileSystemCaseComparison == StringComparison.Ordinal;
      if (caseSensitiveOs && distinctFilesExist) {
        // The include `file.dfy` selects only `file.dfy`, never the unrelated `File.dfy`.
        Assert.Contains("file.dfy", matched);
        Assert.DoesNotContain("File.dfy", matched);
      } else {
        // Case-insensitive OS/filesystem: the include still resolves the (single) file.
        Assert.NotEmpty(matched);
      }
    }
    finally {
      Directory.Delete(directory, true);
    }
  }
}
