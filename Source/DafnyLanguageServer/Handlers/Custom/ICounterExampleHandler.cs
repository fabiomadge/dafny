using OmniSharp.Extensions.JsonRpc;

namespace DafnyLang.LanguageServer.Handlers.Custom {
  [Parallel]
  [Method(DafnyRequestNames.CounterExample, Direction.ClientToServer)]
  public interface ICounterExampleHandler : IJsonRpcRequestHandler<CounterExampleParams, CounterExampleList> {
  }
}
