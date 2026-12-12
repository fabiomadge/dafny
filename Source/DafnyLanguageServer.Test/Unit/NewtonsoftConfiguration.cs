using System.Text.RegularExpressions;
using Xunit;

namespace Microsoft.Dafny.LanguageServer.IntegrationTest.Unit {

  public class NewtonsoftConfiguration {
    private void AssertUsesCentralVersion(string csprojFile, string library) {
      var reference = new Regex($"<PackageReference Include=\"{Regex.Escape(library)}\"[^>]*>")
        .Match(System.IO.File.ReadAllText(csprojFile));
      Assert.True(reference.Success, $"Could not find {library}'s reference in {csprojFile}");
      Assert.DoesNotContain("Version", reference.Value);
    }

    // Both projects use Newtonsoft.Json's version in Directory.Packages.props, since neither overrides it.
    [Fact]
    public void NewtonsoftVersionMatch() {
      AssertUsesCentralVersion(@"../../../../DafnyLanguageServer/DafnyLanguageServer.csproj", "Newtonsoft.Json");
      AssertUsesCentralVersion(@"../../../../DafnyDriver/DafnyDriver.csproj", "Newtonsoft.Json");
    }
  }
}
