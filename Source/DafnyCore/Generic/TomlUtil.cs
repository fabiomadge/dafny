using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Dafny;
using Tomlyn.Model;
using Type = System.Type;

namespace DafnyCore.Generic;

public static class TomlUtil {

  /// <summary>
  /// The options to record in a .doo manifest, in the order to write them.
  /// An option whose value is null or an empty list is left out, since Dafny reads a missing option as its default,
  /// and lists come after the other values, as in the manifests of earlier Dafny releases.
  /// So the manifest does not depend on how a version of Tomlyn writes such values.
  /// </summary>
  public static Dictionary<string, object> RecordedOptions(IEnumerable<KeyValuePair<string, object>> options) {
    return options
      .Where(option => option.Value != null && !IsEmptyList(option.Value))
      .OrderBy(option => IsList(option.Value))
      .ToDictionary(option => option.Key, option => option.Value);
  }

  private static bool IsList(object value) => value is IEnumerable and not string;

  private static bool IsEmptyList(object value) => IsList(value) && !((IEnumerable)value).Cast<object>().Any();

  public static bool TryGetValueFromToml(ErrorReporter reporter, IOrigin origin, string sourceDir, string tomlPath,
    Type type, object tomlValue, out object value) {
    if (tomlValue == null) {
      value = null;
      return false;
    }

    if (type.IsAssignableFrom(typeof(List<string>))) {
      return TryGetListValueFromToml<string>(reporter, origin, sourceDir, tomlPath, (TomlArray)tomlValue, out value);
    }
    if (type.IsAssignableFrom(typeof(List<FileInfo>))) {
      return TryGetListValueFromToml<FileInfo>(reporter, origin, sourceDir, tomlPath, (TomlArray)tomlValue, out value);
    }

    if (tomlValue is string tomlString) {
      if (type == typeof(FileInfo)) {
        // Need to make sure relative paths are interpreted relative to the source of the value,
        // not the current directory.
        var fullPath = sourceDir != null ? Path.GetFullPath(tomlString, sourceDir) : tomlString;
        value = new FileInfo(fullPath);
        return true;
      }

      if (typeof(Enum).IsAssignableFrom(type)) {
        try {
          value = Enum.Parse(type, tomlString);
          return true;
        } catch (ArgumentException) {
          value = null;
          return false;
        }
      }
    }

    if (!type.IsInstanceOfType(tomlValue)) {
      if (type == typeof(string)) {
        value = tomlValue.ToString();
        return true;
      }
      reporter.Error(MessageSource.Project, origin, $"property '{tomlPath}' is of type '{tomlValue.GetType()}' but should be of type '{type}'");
      value = null;
      return false;
    }

    value = tomlValue;
    return true;
  }

  private static bool TryGetListValueFromToml<T>(ErrorReporter reporter, IOrigin origin, string sourceDir, string tomlPath, TomlArray tomlValue, out object value) {
    var success = true;
    value = tomlValue.Select((e, i) => {
      if (TryGetValueFromToml(reporter, origin, sourceDir, $"{tomlPath}[{i}]", typeof(T), e, out var elementValue)) {
        return (T)elementValue;
      }
      success = false;
      return default(T);
    }).ToList();
    return success;
  }
}