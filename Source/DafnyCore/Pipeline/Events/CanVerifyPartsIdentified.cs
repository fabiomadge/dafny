using System.Collections.Generic;
using Microsoft.Boogie;

namespace DafnyLang;

public record CanVerifyPartsIdentified(ICanVerify CanVerify, IReadOnlyList<IVerificationTask> Parts) : ICompilationEvent {
}