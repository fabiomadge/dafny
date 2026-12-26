using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;

namespace DafnyLang;

public record FinishedResolution(ResolutionResult Result) : ICompilationEvent;