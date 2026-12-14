// Copyright by the contributors to the Dafny Project
// SPDX-License-Identifier: MIT

#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DafnyCore.Test;
using Microsoft.Dafny;
using Xunit;

namespace DafnyTestGeneration.Test {
  public class RunResults : Setup {
    private readonly TextWriter output;

    public RunResults(ITestOutputHelper output) {
      this.output = new WriterFromOutputHelper(output);
    }

    /// A run that fails while another is in progress, as runs in one process can, does not fail that other run.
    [Fact]
    public async Task AFailingRunDoesNotFailARunInProgress() {
      const string passing = @"
module M {
  method {:testEntry} Abs(x: int) returns (r: int) {
    if x < 0 {
      r := -x;
    } else {
      r := x;
    }
  }
}";
      const string failing = @"
module N {
  method {:testEntry} M() {
    var x: int := true;
  }
}";
      var options = GetDafnyOptions(new List<Action<DafnyOptions>>(), output);
      var first = new Modifications(options);
      var firstRun = TestGenerator.GetTestClassForProgram(new StringReader(passing), null, options, cache: first)
        .GetAsyncEnumerator();
      Assert.True(await firstRun.MoveNextAsync());

      var otherOptions = GetDafnyOptions(new List<Action<DafnyOptions>>(), output);
      var second = new Modifications(otherOptions);
      await TestGenerator.GetTestClassForProgram(new StringReader(failing), null, otherOptions, cache: second).ToListAsync();
      while (await firstRun.MoveNextAsync()) {
      }

      Assert.True(second.Failed);
      Assert.False(first.Failed);
    }
  }
}
