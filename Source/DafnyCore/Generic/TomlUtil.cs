using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Microsoft.Dafny;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Parsing;
using Tomlyn.Syntax;
using Type = System.Type;

namespace DafnyCore.Generic;

public static class TomlUtil {

  // The keys of Dafny's TOML files are the snake_case names of their model's properties.
  private static readonly JsonNamingPolicy KeyPolicy = JsonNamingPolicy.SnakeCaseLower;

  private static readonly TomlSerializerOptions SerializerOptions = new() {
    PropertyNamingPolicy = KeyPolicy
  };

  /// <summary>
  /// Reads a TOML document into a T, whose properties, in snake_case, are the document's top-level keys.
  /// Throws a TomlException, with positions, if the text is not valid TOML,
  /// has a key that T does not have, or has a value of the wrong type.
  /// </summary>
  public static T Read<T>(string text, Func<string, string> unknownKeyMessage = null) {
    // TomlSerializer by itself accepts a key that is defined twice, and skips keys that T does not have.
    var document = SyntaxParser.Parse(text);
    if (document.HasErrors) {
      throw new TomlException(document.Diagnostics);
    }

    var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
      .Select(property => KeyPolicy.ConvertName(property.Name)).ToHashSet();
    var unknownKeys = new DiagnosticsBag();
    foreach (var key in document.KeyValues.Select(keyValue => keyValue.Key).Concat(document.Tables.Select(table => table.Name))) {
      var name = key?.Key switch {
        BareKeySyntax bareKey => bareKey.Key?.Text,
        StringValueSyntax quotedKey => quotedKey.Value,
        _ => null
      };
      if (name != null && !properties.Contains(name)) {
        unknownKeys.Error(key.Key.Span, unknownKeyMessage?.Invoke(name) ??
                                        $"The property `{name}` was not found on object type {typeof(T).FullName}");
      }
    }
    if (unknownKeys.HasErrors) {
      throw new TomlException(unknownKeys);
    }

    return TomlSerializer.Deserialize<T>(text, SerializerOptions);
  }

  public static string Write<T>(T model) {
    return TomlSerializer.Serialize(model, SerializerOptions);
  }

  /// <summary>
  /// The options to record in a .doo manifest or a translation record, in their TOML form and in the order to write them.
  /// An option whose value is null or an empty list is left out, since Dafny reads a missing option as its default,
  /// and lists come after the other values, as in the files of earlier Dafny releases.
  /// So the file does not depend on how a version of Tomlyn writes such values.
  /// </summary>
  public static Dictionary<string, object> RecordedOptions(IEnumerable<KeyValuePair<string, object>> options) {
    return options
      .Select(option => (option.Key, Value: TomlValue(option.Value)))
      .Where(option => option.Value != null)
      .OrderBy(option => option.Value is TomlArray)
      .ToDictionary(option => option.Key, option => option.Value);
  }

  // An enum as its name, which Tomlyn writes as a number, and a list as an array, which Tomlyn cannot write
  // as a value of type object; null for an empty list.
  private static object TomlValue(object value) {
    switch (value) {
      case string:
        return value;
      case Enum:
        return value.ToString();
      case IEnumerable list: {
          var array = new TomlArray();
          foreach (var element in list) {
            var tomlElement = TomlValue(element);
            if (tomlElement != null) {
              array.Add(tomlElement);
            }
          }
          return array.Count == 0 ? null : array;
        }
      default:
        return value;
    }
  }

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