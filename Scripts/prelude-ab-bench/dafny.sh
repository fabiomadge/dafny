#!/bin/bash
# Run this checkout's Dafny CLI (Binaries/Dafny.dll, from `dotnet build Source/Dafny/Dafny.csproj`), or $DAFNY_DLL's,
# with $DAFNY_EXTRA appended to every command line (for instance "--boogie /typeEncoding:m"); $DOTNET picks the runtime.
HERE=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
export PATH="$HOME/.dotnet:$PATH"
ulimit -c 0  # a crashing run must not stall its worker while the host writes a core dump
exec "${DOTNET:-dotnet}" "${DAFNY_DLL:-$HERE/../../Binaries/Dafny.dll}" "$@" $DAFNY_EXTRA
