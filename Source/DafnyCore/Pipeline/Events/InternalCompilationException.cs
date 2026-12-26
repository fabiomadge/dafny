using System;

namespace DafnyLang;

public record InternalCompilationException(MessageSource Source, Exception Exception) : ICompilationEvent {
}