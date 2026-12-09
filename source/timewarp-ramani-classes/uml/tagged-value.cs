#region Purpose
// One tag of an applied stereotype and its value (UML 2.5.1 12.3.4, stereotype property value).
#endregion
#region Design
// Value is the value the record holds: the argument, or the parameter default when the argument was
// omitted. An enum tag holds the enum member. IsDefault is true when Value equals the declared default, so
// the diagram can leave it out.
//
// Name:
// Gets the tag name, the primary-constructor parameter name.
//
// Value:
// Gets the tag value.
//
// IsDefault:
// Gets whether the value is the parameter's declared default.
//
// ValueText:
// Gets the value as UML notation writes it: a string in double quotes, a char in single quotes, true or
// false, an enum member by name, null, or a number in the invariant culture.
//
// ToString:
// Returns `name = value`.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class TaggedValue
{
  internal TaggedValue(string name, object? value, bool isDefault)
  {
    Name = name;
    Value = value;
    IsDefault = isDefault;
  }

  public string Name { get; }

  public object? Value { get; }

  public bool IsDefault { get; }

  public string ValueText => Value switch
  {
    null => "null",
    string text => "\"" + text + "\"",
    char character => "'" + character.ToString() + "'",
    bool flag => flag ? "true" : "false",
    Enum memberEnum => memberEnum.ToString(),
    IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
    _ => Value.ToString() ?? string.Empty,
  };

  public override string ToString() => Name + " = " + ValueText;
}
