using System.Threading.Tasks;
using Microsoft.Dafny.LanguageServer.IntegrationTest.Util;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Microsoft.Dafny.LanguageServer.IntegrationTest.Various;

public class CacheVerificationTest : ClientBasedLanguageServerTest {

  /// <summary>
  /// The tests of cached gutter icons ask for caching like this. They run the server without the Dafny CLI, so the
  /// server must bind its options without the CLI's help.
  /// </summary>
  [Fact]
  public async Task AServerSetUpToCacheVerificationCachesIt() {
    await SetUp(options => options.Set(LanguageServer.VerifySnapshots, 1U));
    Assert.Equal(1, Server.GetRequiredService<DafnyOptions>().VerifySnapshots);
  }

  public CacheVerificationTest(ITestOutputHelper output, LogLevel dafnyLogLevel = LogLevel.Information) : base(output, dafnyLogLevel) {
  }
}
