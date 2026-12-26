using System;
using Microsoft.Boogie;

namespace DafnyLang;

public record BoogieException(ICanVerify CanVerify, IVerificationTask Task, Exception Exception) : ICompilationEvent;