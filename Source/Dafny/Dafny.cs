using System.Threading.Tasks;
using DafnyLang;

namespace Dafny;

public class Dafny {
  public static Task<int> Main(string[] args) {
    return DafnyBackwardsCompatibleCli.Main(args);
  }
}
