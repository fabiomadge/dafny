namespace DafnyLang;

public record ScheduledVerification(ICanVerify CanVerify) : ICompilationEvent {
}