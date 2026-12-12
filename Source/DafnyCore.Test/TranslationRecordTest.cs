using DafnyCore.Generic;
using DafnyCore.Options;

namespace DafnyCore.Test;

public class TranslationRecordTest {
  // Other Dafny releases read this text.
  [Fact]
  public void Format() {
    var record = new TranslationRecord {
      FileFormatVersion = "1.0",
      DafnyVersion = "4.11.1.0",
      OptionsByModule = new() {
        ["Foo"] = TomlUtil.RecordedOptions(new Dictionary<string, object?> {
          { "go-module-name", "GoModule1" },
          { "legacy-module-names", false },
          { "outer-module", null },
        }),
        ["Some.Nested.Module"] = TomlUtil.RecordedOptions(new Dictionary<string, object?> {
          { "python-module-name", "SomeNestedModule" },
        }),
        ["Odd_Name'"] = TomlUtil.RecordedOptions(new Dictionary<string, object?>()),
      }
    };
    var writer = new StringWriter();
    record.Write(writer);
    Assert.Equal("""
      file_format_version = "1.0"
      dafny_version = "4.11.1.0"
      [options_by_module.Foo]
      go-module-name = "GoModule1"
      legacy-module-names = false
      [options_by_module."Some.Nested.Module"]
      python-module-name = "SomeNestedModule"
      [options_by_module."Odd_Name'"]

      """.ReplaceLineEndings("\n"), writer.ToString());
  }
}
