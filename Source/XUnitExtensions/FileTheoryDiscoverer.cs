using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;
using Xunit.v3;

namespace XUnitExtensions {
  public class FileTheoryDiscoverer : TheoryDiscoverer {

    public override ValueTask<IReadOnlyCollection<IXunitTestCase>> Discover(ITestFrameworkDiscoveryOptions discoveryOptions,
      IXunitTestMethod testMethod, IFactAttribute factAttribute) {
      // This discoverer requires pre-enumeration in order to assign a collection to each test case.
      discoveryOptions.SetValue("xunit.discovery.PreEnumerateTheories", true);
      return base.Discover(discoveryOptions, testMethod, factAttribute);
    }

    protected override ValueTask<IReadOnlyCollection<IXunitTestCase>> CreateTestCasesForDataRow(
      ITestFrameworkDiscoveryOptions discoveryOptions, IXunitTestMethod testMethod, ITheoryAttribute theoryAttribute,
      ITheoryDataRow dataRow, object?[] testMethodArguments, string? index) {
      if (dataRow is not FileTheoryDataRow fileRow) {
        return base.CreateTestCasesForDataRow(discoveryOptions, testMethod, theoryAttribute, dataRow, testMethodArguments, index);
      }

      var displayName = fileRow.TestDisplayName is { } rowName
        ? rowName + index
        : TestIntrospectionHelper.GetTestCaseDetailsForTheoryDataRow(discoveryOptions, testMethod, theoryAttribute,
          dataRow, testMethodArguments, index).TestCaseDisplayName;

      // A test collection of its own lets the row run in parallel with the other rows,
      // and TestCollectionShardFilter shard it on its own.
      // The test case reaches its collection through its test method, so it survives serialization.
      var collection = testMethod.TestClass.TestCollection;
      var rowCollection = new XunitTestCollection(collection.TestAssembly, collection.CollectionDefinition,
        collection.DisableParallelization, "Test collection for " + displayName);
      var rowMethod = new XunitTestMethod(new XunitTestClass(testMethod.TestClass.Class, rowCollection),
        testMethod.Method, testMethod.TestMethodArguments);
      var details = TestIntrospectionHelper.GetTestCaseDetailsForTheoryDataRow(discoveryOptions, rowMethod,
        theoryAttribute, dataRow, testMethodArguments, index);

      var testCase = new XunitTestCase(
        details.ResolvedTestMethod,
        displayName,
        details.UniqueID,
        details.Explicit,
        dataRow.Label,
        dataRow.DisableParallelization ?? false,
        details.SkipExceptions,
        details.SkipReason,
        details.SkipType,
        details.SkipUnless,
        details.SkipWhen,
        TestIntrospectionHelper.GetTraits(rowMethod, dataRow),
        testMethodArguments,
        fileRow.SourceFilePath ?? details.SourceFilePath,
        fileRow.SourceFilePath != null ? fileRow.SourceLineNumber : details.SourceLineNumber,
        details.Timeout);
      return new(new IXunitTestCase[] { testCase });
    }
  }
}
