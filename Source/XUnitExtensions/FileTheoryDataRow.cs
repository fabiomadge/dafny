using Xunit;

namespace XUnitExtensions {
  /// <summary>
  /// A data row of a <see cref="FileTheoryAttribute"/> test. <see cref="FileTheoryDiscoverer"/> runs each such row
  /// in a test collection of its own.
  /// </summary>
  public class FileTheoryDataRow(params object?[] data) : TheoryDataRowBase {
    /// <summary>
    /// The source file reported for the test, instead of the test method's; for example the file the row tests.
    /// </summary>
    public string? SourceFilePath { get; set; }
    public int? SourceLineNumber { get; set; }

    protected override object?[] GetData() => data;
  }
}
